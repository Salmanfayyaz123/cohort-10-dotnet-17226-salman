namespace Api.DTOs.Dashboard;

public class DashboardCountsDto
{
    public int Total { get; set; }
    public int Pending { get; set; }
    public int InProgress { get; set; }
    public int Completed { get; set; }

    // Past the due date and not completed
    public int Overdue { get; set; }
}