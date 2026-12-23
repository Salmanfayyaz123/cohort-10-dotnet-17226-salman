using System.Globalization;
using System.Text;
using Api.DTOs.Tasks;
using Api.Enums;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace Api.Services;

// Turns a list of tasks into a CSV, Excel or PDF file
public static class TaskFileWriter
{
    public const string CsvContentType = "text/csv";
    public const string ExcelContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
    public const string PdfContentType = "application/pdf";

    // Column order for CSV and Excel files; the import expects the same names
    public static IReadOnlyList<string> ColumnNames { get; } =
        ["Title", "Description", "Status", "Priority", "DueDate", "Category", "AssignedToEmail"];

    // Spreadsheet apps treat CSV cells starting with these characters as formulas
    internal static readonly char[] FormulaStartCharacters = ['=', '+', '-', '@', '\t', '\r'];

    private static readonly string[] PdfHeaders = ["Task", "Status", "Priority", "Due", "Category", "Assigned to"];

    static TaskFileWriter()
    {
        // QuestPDF's free Community licence (individuals, students and small companies)
        QuestPDF.Settings.License = LicenseType.Community;
    }

       public static byte[] WriteCsv(IReadOnlyList<TaskDto> tasks)
    {
        var csv = new StringBuilder();
        csv.Append(CsvFile.WriteLine(ColumnNames)).Append("\r\n");

        foreach (var task in tasks)
        {
            csv.Append(CsvFile.WriteLine(
            [
                ProtectCell(task.Title),
                ProtectCell(task.Description),
                task.Status.ToString(),
                task.Priority.ToString(),
                task.DueDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                ProtectCell(task.CategoryName),
                ProtectCell(task.AssignedToEmail)
            ])).Append("\r\n");
        }

        // The UTF-8 marker at the start makes Excel show non-English characters correctly
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(csv.ToString())];
    }
    public static byte[] WriteExcel(IReadOnlyList<TaskDto> tasks)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Tasks");

        for (var column = 0; column < ColumnNames.Count; column++)
        {
            sheet.Cell(1, column + 1).Value = ColumnNames[column];
        }

        var row = 2;
        foreach (var task in tasks)
        {
            // Values are stored as plain text, so a title like "=SUM(...)" is never run as a formula
            sheet.Cell(row, 1).Value = task.Title;
            sheet.Cell(row, 2).Value = task.Description ?? string.Empty;
            sheet.Cell(row, 3).Value = task.Status.ToString();
            sheet.Cell(row, 4).Value = task.Priority.ToString();

            if (task.DueDate is not null)
            {
                // A real date cell, shown as YYYY-MM-DD
                sheet.Cell(row, 5).Value = task.DueDate.Value.Date;
                sheet.Cell(row, 5).Style.DateFormat.Format = "yyyy-mm-dd";
            }

            sheet.Cell(row, 6).Value = task.CategoryName ?? string.Empty;
            sheet.Cell(row, 7).Value = task.AssignedToEmail;
            row++;
        }

        var header = sheet.Range(1, 1, 1, ColumnNames.Count);
        header.Style.Font.Bold = true;
        header.Style.Fill.BackgroundColor = XLColor.LightGray;
        sheet.SheetView.FreezeRows(1);

        sheet.Columns().AdjustToContents();
        foreach (var column in sheet.ColumnsUsed())
        {
            column.Width = Math.Min(column.Width, 60);
        }

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    public static byte[] WritePdf(IReadOnlyList<TaskDto> tasks)
    {
        var exportedOn = DateTime.UtcNow.ToString("dd MMM yyyy", CultureInfo.InvariantCulture);

        return Document.Create(document =>
        {
            document.Page(page =>
            {
                page.Size(PageSizes.A4.Landscape());
                page.Margin(30);
                page.DefaultTextStyle(text => text.FontSize(9));

                page.Header().Column(header =>
                {
                    header.Item().Text("Tasks").FontSize(16).SemiBold();
                    header.Item().Text($"Exported {exportedOn} · {tasks.Count} task(s)").FontColor(Colors.Grey.Darken1);
                });

                page.Content().PaddingTop(12).Table(table =>
                {
                    table.ColumnsDefinition(columns =>
                    {
                        columns.RelativeColumn(4f);    // Task (title + description)
                        columns.RelativeColumn(1.4f);  // Status
                        columns.RelativeColumn(1.2f);  // Priority
                        columns.RelativeColumn(1.4f);  // Due
                        columns.RelativeColumn(1.6f);  // Category
                        columns.RelativeColumn(2.2f);  // Assigned to
                    });

                    // Repeated at the top of every page
                    table.Header(header =>
                    {
                        foreach (var title in PdfHeaders)
                        {
                            header.Cell().Element(HeaderCell).Text(title).SemiBold();
                        }
                    });

                    foreach (var task in tasks)
                    {
                        table.Cell().Element(BodyCell).Column(cell =>
                        {
                            cell.Item().Text(task.Title).SemiBold();
                            if (!string.IsNullOrWhiteSpace(task.Description))
                            {
                                cell.Item().Text(task.Description).FontColor(Colors.Grey.Darken1);
                            }
                        });
                        table.Cell().Element(BodyCell).Text(StatusLabel(task.Status));
                        table.Cell().Element(BodyCell).Text(task.Priority.ToString());
                        table.Cell().Element(BodyCell).Text(
                            task.DueDate?.ToString("dd MMM yyyy", CultureInfo.InvariantCulture) ?? "—");
                        table.Cell().Element(BodyCell).Text(task.CategoryName ?? "—");
                        table.Cell().Element(BodyCell).Text(task.AssignedToName);
                    }
                });

                page.Footer().AlignCenter().Text(text =>
                {
                    text.Span("Page ");
                    text.CurrentPageNumber();
                    text.Span(" of ");
                    text.TotalPages();
                });
            });
        }).GeneratePdf();
    }

    private static string StatusLabel(TaskItemStatus status) =>
        status == TaskItemStatus.InProgress ? "In progress" : status.ToString();

    private static IContainer HeaderCell(IContainer container) =>
        container.Background(Colors.Grey.Lighten3).PaddingVertical(5).PaddingHorizontal(4);

    private static IContainer BodyCell(IContainer container) =>
        container.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5).PaddingHorizontal(4);

    // Stops a spreadsheet from running a CSV cell like "=HYPERLINK(...)" as a formula
    private static string? ProtectCell(string? value) =>
        !string.IsNullOrEmpty(value) && FormulaStartCharacters.Contains(value[0]) ? "'" + value : value;
}