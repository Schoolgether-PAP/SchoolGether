using System.Globalization;
using SchoolGether.Application.Identity;

namespace SchoolGether.Infrastructure.Identity;

public sealed class ProfilePhotoStorage(ProfilePhotoOptions options) : IProfilePhotoStorage
{
    public async Task<byte[]?> ReadAsync(int userId, CancellationToken ct)
    {
        var path = FilePath(userId);
        if (!File.Exists(path)) return null;
        await using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, 8192, true);
        if (input.Length > ProfilePhotoService.MaximumBytes) throw new ProfilePhotoException("InvalidPhoto");
        var bytes = new byte[(int)input.Length]; await input.ReadExactlyAsync(bytes, ct); return bytes;
    }
    public async Task ReplaceAsync(int userId, byte[] bytes, CancellationToken ct)
    {
        var path = FilePath(userId);
        Directory.CreateDirectory(options.FilesRoot);
        EnsureNoLinks(options.FilesRoot);
        var temporary = System.IO.Path.Combine(options.FilesRoot, Guid.NewGuid().ToString("N") + ".upload");
        try
        {
            await using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None, 8192, true))
            { await output.WriteAsync(bytes, ct); await output.FlushAsync(ct); output.Flush(flushToDisk: true); }
            ct.ThrowIfCancellationRequested();
            EnsureNoLinks(path);
            File.Move(temporary, path, overwrite: true); // Same-directory replacement is atomic.
        }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
    }
    public Task DeleteAsync(int userId, CancellationToken ct)
    { ct.ThrowIfCancellationRequested(); var path = FilePath(userId); if (File.Exists(path)) File.Delete(path); return Task.CompletedTask; }
    private string FilePath(int id)
    {
        if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
        var path = System.IO.Path.Combine(options.FilesRoot, id.ToString(CultureInfo.InvariantCulture) + ".photo");
        EnsureNoLinks(path); return path;
    }
    private static void EnsureNoLinks(string path)
    {
        for (var item = new FileInfo(System.IO.Path.GetFullPath(path)); item is not null; item = item.Directory is { } parent ? new FileInfo(parent.FullName) : null)
            if ((File.Exists(item.FullName) || Directory.Exists(item.FullName)) && (File.GetAttributes(item.FullName) & FileAttributes.ReparsePoint) != 0)
                throw new IOException("ProfilePhotoStorageUnavailable");
    }
}
