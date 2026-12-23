using System.Globalization;
using System.Text;
using Api.DTOs.Tasks;
using Api.Middleware;
using ClosedXML.Excel;
namespace Api.Services;

// Reads task rows from an uploaded .csv or .xlsx file.
// Checking the values (status, dates, users...) happens in TaskTransferService.
public static class TaskFileReader
{
    public const int MaxRows = 500;

    private const string HeaderHelp =
        "The first row must be a header with at least a Title column. Download the template to see the format.";

    public static async Task<List<TaskFileRow>> ReadAsync(Stream stream, string fileName, CancellationToken cancellationToken)
    {
        var extension = Path.GetExtension(fileName).ToLowerInvariant();

        return extension switch
        {
            ".csv" => await ReadCsvAsync(stream, cancellationToken),
            ".xlsx" => await ReadExcelAsync(stream, cancellationToken),
            _ => throw new BadRequestException("Only .csv and .xlsx files can be imported.")
        };
    }

      private static async Task<List<TaskFileRow>> ReadCsvAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var text = await reader.ReadToEndAsync(cancellationToken);

        List<CsvRecord> records;
        try
        {
            records = CsvFile.Parse(text);
        }
        catch (FormatException)
        {
            throw new BadRequestException("The file could not be read as CSV. Download the template to see the format.");
        }

        var rows = new List<TaskFileRow>();
        if (records.Count == 0)
        {
            return rows;
        }

        var columns = MapColumns(records[0].Fields.Select((name, index) => (name, index)));

        foreach (var record in records.Skip(1))
        {
            cancellationToken.ThrowIfCancellationRequested();
            EnsureRoomFor(rows);

            rows.Add(ToRow(record.LineNumber, name =>
                columns.TryGetValue(name, out var index) && index < record.Fields.Count
                    ? UnprotectCell(record.Fields[index])
                    : null));
        }

        return rows;
    }
    private static async Task<List<TaskFileRow>> ReadExcelAsync(Stream stream, CancellationToken cancellationToken)
    {
        // ClosedXML needs a stream it can move around in; uploads are at most 1 MB
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;

        using var workbook = OpenWorkbook(buffer);
        var sheet = workbook.Worksheets.First();
        var rows = new List<TaskFileRow>();

        var headerRow = sheet.FirstRowUsed();
        if (headerRow is null)
        {
            return rows;
        }

        var columns = MapColumns(headerRow.CellsUsed().Select(cell => (cell.GetString(), cell.Address.ColumnNumber)));

        foreach (var row in sheet.RowsUsed().Where(r => r.RowNumber() > headerRow.RowNumber()))
        {
            cancellationToken.ThrowIfCancellationRequested();
            EnsureRoomFor(rows);

            rows.Add(ToRow(row.RowNumber(), name =>
                columns.TryGetValue(name, out var column) ? CellText(row.Cell(column)) : null));
        }

        return rows;
    }

    private static XLWorkbook OpenWorkbook(Stream stream)
    {
        try
        {
            return new XLWorkbook(stream);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new BadRequestException("The file could not be read as an Excel workbook (.xlsx).");
        }
    }

    // Column name -> position. Case and spaces don't matter: "Due Date" works like "DueDate".
    private static Dictionary<string, int> MapColumns(IEnumerable<(string Name, int Position)> headers)
    {
        var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        foreach (var (name, position) in headers)
        {
            columns.TryAdd(name.Replace(" ", string.Empty, StringComparison.Ordinal).Trim(), position);
        }

        if (!columns.ContainsKey("Title"))
        {
            throw new BadRequestException(HeaderHelp);
        }

        return columns;
    }

    private static TaskFileRow ToRow(int rowNumber, Func<string, string?> value) => new()
    {
        RowNumber = rowNumber,
        Title = value("Title"),
        Description = value("Description"),
        Status = value("Status"),
        Priority = value("Priority"),
        DueDate = value("DueDate"),
        Category = value("Category"),
        AssignedToEmail = value("AssignedToEmail")
    };

    // Real Excel date cells come back as YYYY-MM-DD, so Excel's own date display never breaks the import
    private static string? CellText(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return null;
        }

        return cell.DataType == XLDataType.DateTime
            ? cell.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : cell.GetFormattedString().Trim();
    }

    private static void EnsureRoomFor(List<TaskFileRow> rows)
    {
        if (rows.Count == MaxRows)
        {
            throw new BadRequestException($"A file can contain at most {MaxRows} tasks.");
        }
    }

    // Removes the formula protection that our CSV export adds, so exported files import cleanly
    private static string? UnprotectCell(string? value) =>
        value is { Length: > 1 } && value[0] == '\'' && TaskFileWriter.FormulaStartCharacters.Contains(value[1])
            ? value[1..]
            : value;
}