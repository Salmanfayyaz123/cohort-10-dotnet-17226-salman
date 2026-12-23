using Api.DTOs.Tasks;

namespace Api.Services;

public interface ITaskTransferService
{
    // format: "csv", "xlsx" (or "excel") or "pdf"
    Task<ExportFile> ExportAsync(TaskQuery query, string? format, CurrentUser currentUser, CancellationToken cancellationToken);

    // fileName decides how the file is read: .csv or .xlsx
    Task<TaskImportResultDto> ImportAsync(Stream fileStream, string fileName, CurrentUser currentUser, CancellationToken cancellationToken);
}