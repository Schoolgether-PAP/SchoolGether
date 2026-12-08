namespace SchoolGether.Domain.Coursework;

public interface ICourseworkFile
{
    string? FileKey { get; } string? FileName { get; } string? FileContentType { get; } string? FileHash { get; }
    long? FileSize { get; } Guid? FileClientId { get; }
}
internal static class CourseworkFileValidation
{
    internal static void Check(Guid clientId, string key, string name, string contentType, long size, string hash)
    {
        if (clientId == Guid.Empty || key.Length != 32 || key.Any(x => !char.IsAsciiHexDigit(x)) || string.IsNullOrWhiteSpace(name) || name.Length > 180 || string.IsNullOrWhiteSpace(contentType) || contentType.Length > 120 || size is <= 0 or > 10 * 1024 * 1024 || hash.Length != 64 || hash.Any(x => !char.IsAsciiHexDigit(x))) throw new CourseworkException("InvalidFile");
    }
}
public sealed partial class CourseworkTask : ICourseworkFile
{
    public string? FileKey { get; private set; } public string? FileName { get; private set; }
    public string? FileContentType { get; private set; } public string? FileHash { get; private set; }
    public long? FileSize { get; private set; } public Guid? FileClientId { get; private set; }
    public void Attach(long version, Guid clientId, string key, string name, string type, long size, string hash, DateTime now)
    {
        Check(version); if (IsPublished) throw new CourseworkException("StateConflict");
        CourseworkFileValidation.Check(clientId, key, name, type, size, hash);
        FileKey = key; FileName = name; FileContentType = type; FileHash = hash; FileSize = size; FileClientId = clientId; Touch(now);
    }
}
public sealed partial class CourseworkSubmission : ICourseworkFile
{
    public string? FileKey { get; private set; } public string? FileName { get; private set; }
    public string? FileContentType { get; private set; } public string? FileHash { get; private set; }
    public long? FileSize { get; private set; } public Guid? FileClientId { get; private set; }
    public void Attach(long version, Guid clientId, string key, string name, string type, long size, string hash, DateTime now)
    {
        Check(version); if (SubmittedAt is not null) throw new CourseworkException("StateConflict");
        CourseworkFileValidation.Check(clientId, key, name, type, size, hash);
        FileKey = key; FileName = name; FileContentType = type; FileHash = hash; FileSize = size; FileClientId = clientId; Touch(now);
    }
}
