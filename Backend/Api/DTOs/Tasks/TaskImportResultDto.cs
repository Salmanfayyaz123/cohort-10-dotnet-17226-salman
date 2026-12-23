namespace Api.DTOs.Tasks;

public class TaskImportResultDto
{
    public int ImportedCount { get; set; }
    public IReadOnlyList<TaskImportErrorDto> Errors { get; set; } = [];
}

public class TaskImportErrorDto
{
    // Line number in the file (line 1 is the header)
    public int Row { get; set; }
    public string Message { get; set; } = string.Empty;
}