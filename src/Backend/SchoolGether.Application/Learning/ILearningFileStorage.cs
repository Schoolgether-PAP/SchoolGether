namespace SchoolGether.Application.Learning;

public sealed record PreparedLearningFile(string Key, string Name, string ContentType, long Size, string Hash);

public interface ILearningFileStorage
{
    bool Enabled { get; }
    Task<PreparedLearningFile> SaveAsync(string name, Stream content, CancellationToken ct);
    Task<Stream> OpenAsync(string key, CancellationToken ct);
    Task DeleteAsync(string key, CancellationToken ct);
    void Release(string key);
}
