namespace Api.Services;

// What changed, and whose screens should refresh (admins are always told as well)
public sealed record TaskChange(string Type, int? TaskId, IReadOnlyCollection<string> UserIds);

public static class TaskChangeTypes
{
    public const string Created = "created";
    public const string Updated = "updated";
    public const string Deleted = "deleted";
    public const string Imported = "imported";
}