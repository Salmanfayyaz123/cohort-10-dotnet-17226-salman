namespace Api.DTOs.Tasks;

public sealed record ExportFile(byte[] Content, string ContentType, string FileName);