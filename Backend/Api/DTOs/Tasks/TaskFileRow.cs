namespace Api.DTOs.Tasks;

// One task row read from an uploaded .csv or .xlsx file. All text, so the service
// can give a clear message for each bad value.
public class TaskFileRow
{
    // Line number in the file (line 1 is the header), used in error messages
    public int RowNumber { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Status { get; set; }
    public string? Priority { get; set; }
    public string? DueDate { get; set; }
    public string? Category { get; set; }
    public string? AssignedToEmail { get; set; }
}