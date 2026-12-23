using System.Globalization;
using Api.Data;
using Api.DTOs.Tasks;
using Api.Enums;
using Api.Middleware;
using Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Api.Services;

public class TaskTransferService(
    AppDBContext db,
    ITaskService taskService,
    ITaskNotifier notifier,
    ILogger<TaskTransferService> logger) : ITaskTransferService
{
    public async Task<ExportFile> ExportAsync(
        TaskQuery query, string? format, CurrentUser currentUser, CancellationToken cancellationToken)
    {
        var fileFormat = (format ?? "csv").Trim().ToLowerInvariant();
        if (fileFormat is not ("csv" or "xlsx" or "excel" or "pdf"))
        {
            throw new BadRequestException("Export format must be csv, xlsx or pdf.");
        }

        // Same tasks and filters as the task list, so users only ever export what they can see
        var tasks = await taskService.GetTasksAsync(query, currentUser, cancellationToken);
        var fileName = $"tasks-{DateTime.UtcNow:yyyy-MM-dd}";

        return fileFormat switch
        {
                        "csv" => new ExportFile(
                TaskFileWriter.WriteCsv(tasks), TaskFileWriter.CsvContentType, $"{fileName}.csv"),
            "pdf" => new ExportFile(
                TaskFileWriter.WritePdf(tasks), TaskFileWriter.PdfContentType, $"{fileName}.pdf"),
            _ => new ExportFile(
                TaskFileWriter.WriteExcel(tasks), TaskFileWriter.ExcelContentType, $"{fileName}.xlsx")
        };
    }

    public async Task<TaskImportResultDto> ImportAsync(
        Stream fileStream, string fileName, CurrentUser currentUser, CancellationToken cancellationToken)
    {
        var rows = await TaskFileReader.ReadAsync(fileStream, fileName, cancellationToken);
        if (rows.Count == 0)
        {
            throw new BadRequestException("The file has no tasks to import.");
        }

        var lookups = await LoadLookupsAsync(rows, cancellationToken);
        var now = DateTime.UtcNow;

        var tasks = new List<TaskItem>();
        var errors = new List<TaskImportErrorDto>();

        foreach (var row in rows)
        {
            var (task, error) = BuildTask(row, currentUser, lookups, now);
            if (error is not null)
            {
                errors.Add(new TaskImportErrorDto { Row = row.RowNumber, Message = error });
            }
            else
            {
                tasks.Add(task!);
            }
        }

        // All or nothing: a file with any bad row imports nothing, so it can be fixed
        // and imported again without creating duplicates
        if (errors.Count > 0)
        {
            return new TaskImportResultDto { ImportedCount = 0, Errors = errors };
        }

        db.Tasks.AddRange(tasks);
        await db.SaveChangesAsync(cancellationToken);

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("{Count} tasks imported from {FileName} by {UserId}", tasks.Count, fileName, currentUser.Id);
        }

        var affectedUserIds = tasks.Select(t => t.AssignedToUserId).Append(currentUser.Id).Distinct().ToList();
        await notifier.TaskChangedAsync(
            new TaskChange(TaskChangeTypes.Imported, null, affectedUserIds), cancellationToken);

        return new TaskImportResultDto { ImportedCount = tasks.Count };
    }

    private async Task<ImportLookups> LoadLookupsAsync(List<TaskFileRow> rows, CancellationToken cancellationToken)
    {
        var categoryIdsByName = await db.Categories
            .AsNoTracking()
            .ToDictionaryAsync(c => c.Name, c => c.Id, StringComparer.OrdinalIgnoreCase, cancellationToken);

        // Identity stores emails in upper case in NormalizedEmail
        var emails = rows
            .Select(r => r.AssignedToEmail?.Trim())
            .Where(email => !string.IsNullOrEmpty(email))
            .Select(email => email!.ToUpperInvariant())
            .Distinct()
            .ToList();

        var userIdsByEmail = await db.Users
            .AsNoTracking()
            .Where(u => u.IsActive && u.NormalizedEmail != null && emails.Contains(u.NormalizedEmail))
            .ToDictionaryAsync(u => u.NormalizedEmail!, u => u.Id, cancellationToken);

        return new ImportLookups(categoryIdsByName, userIdsByEmail);
    }

    // Applies the same rules as creating a task by hand
    private static (TaskItem? Task, string? Error) BuildTask(
        TaskFileRow row, CurrentUser currentUser, ImportLookups lookups, DateTime now)
    {
        var title = row.Title?.Trim();
        if (string.IsNullOrEmpty(title))
        {
            return (null, "Title is required.");
        }

        if (title.Length > 200)
        {
            return (null, "Title must be 200 characters or fewer.");
        }

        var description = row.Description?.Trim();
        if (description?.Length > 2000)
        {
            return (null, "Description must be 2000 characters or fewer.");
        }

        if (!TryParseOption(row.Status, TaskItemStatus.Pending, out var status))
        {
            return (null, $"Unknown status '{row.Status}'. Use Pending, InProgress or Completed.");
        }

        if (!TryParseOption(row.Priority, TaskPriority.Medium, out var priority))
        {
            return (null, $"Unknown priority '{row.Priority}'. Use Low, Medium or High.");
        }

        var (dueDate, dateError) = ParseDueDate(row.DueDate, now.Date);
        if (dateError is not null)
        {
            return (null, dateError);
        }

        var (categoryId, categoryError) = ResolveCategory(row.Category, lookups.CategoryIdsByName);
        if (categoryError is not null)
        {
            return (null, categoryError);
        }

        var (assigneeId, assigneeError) = ResolveAssignee(row.AssignedToEmail, currentUser, lookups.UserIdsByEmail);
        if (assigneeError is not null)
        {
            return (null, assigneeError);
        }

        var task = new TaskItem
        {
            Title = title,
            Description = string.IsNullOrEmpty(description) ? null : description,
            Status = status,
            Priority = priority,
            DueDate = dueDate,
            CategoryId = categoryId,
            AssignedToUserId = assigneeId!,
            CreatedByUserId = currentUser.Id,
            CreatedAt = now,
            UpdatedAt = now
        };

        return (task, null);
    }

    // "In progress", "inprogress" and "InProgress" all work; empty uses the default
    private static bool TryParseOption<TEnum>(string? value, TEnum fallback, out TEnum result)
        where TEnum : struct, Enum
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result = fallback;
            return true;
        }

        var compact = value.Replace(" ", string.Empty, StringComparison.Ordinal);
        if (char.IsDigit(compact[0]))
        {
            // Don't accept numbers like "2" for a status
            result = fallback;
            return false;
        }

        return Enum.TryParse(compact, ignoreCase: true, out result) && Enum.IsDefined(result);
    }

    private static (DateTime? DueDate, string? Error) ParseDueDate(string? value, DateTime today)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return (null, null);
        }

        var trimmed = value.Trim();
        if (!DateTime.TryParseExact(trimmed, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var dueDate))
        {
            return (null, $"Due date '{trimmed}' must be in the format YYYY-MM-DD.");
        }

        return dueDate < today
            ? (null, $"Due date {trimmed} is in the past.")
            : (dueDate, null);
    }

    private static (int? CategoryId, string? Error) ResolveCategory(
        string? name, IReadOnlyDictionary<string, int> categoryIdsByName)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return (null, null);
        }

        var trimmed = name.Trim();
        return categoryIdsByName.TryGetValue(trimmed, out var categoryId)
            ? (categoryId, null)
            : (null, $"Category '{trimmed}' does not exist.");
    }

    // Empty = the person importing. Only an admin can import tasks for someone else.
    private static (string? UserId, string? Error) ResolveAssignee(
        string? email, CurrentUser currentUser, IReadOnlyDictionary<string, string> userIdsByEmail)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return (currentUser.Id, null);
        }

        var found = userIdsByEmail.TryGetValue(email.Trim().ToUpperInvariant(), out var userId);
        if (found && userId == currentUser.Id)
        {
            return (userId, null);
        }

        // Same message whether or not the email exists, so users can't use import to discover accounts
        if (!currentUser.IsAdmin)
        {
            return (null, "You can only import tasks for yourself. Leave AssignedToEmail empty.");
        }

        return found
            ? (userId, null)
            : (null, $"No active user with email '{email.Trim()}'.");
    }

    private sealed record ImportLookups(
        IReadOnlyDictionary<string, int> CategoryIdsByName,
        IReadOnlyDictionary<string, string> UserIdsByEmail);
}