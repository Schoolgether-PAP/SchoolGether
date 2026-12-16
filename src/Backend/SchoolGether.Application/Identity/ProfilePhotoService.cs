
namespace SchoolGether.Application.Identity;

public sealed record ProfilePhoto(byte[] Bytes, string ContentType);
public sealed class ProfilePhotoException(string code) : Exception(code) { public string Code { get; } = code; }
public sealed class ProfilePhotoOptions { public string FilesRoot { get; set; } = ""; }
public sealed record ProfilePhotoTransform(string Mode = "crop", double Zoom = 1, double X = .5, double Y = .5)
{
    public void Validate()
    {
        if (Mode is not ("crop" or "fit") || !double.IsFinite(Zoom) || Zoom < 1 || Zoom > 3 ||
            !double.IsFinite(X) || X < 0 || X > 1 || !double.IsFinite(Y) || Y < 0 || Y > 1)
            throw new ProfilePhotoException("InvalidPhotoOptions");
    }
}
public interface IProfilePhotoValidator
{
    Task<byte[]> NormalizeAsync(byte[] bytes, ProfilePhotoTransform transform, CancellationToken ct);
}
public interface IProfilePhotoStorage
{
    Task<byte[]?> ReadAsync(int userId, CancellationToken ct);
    Task ReplaceAsync(int userId, byte[] bytes, CancellationToken ct);
    Task DeleteAsync(int userId, CancellationToken ct);
}

// Every operation resolves the current eligible account; no caller-supplied user/institution IDs.
public sealed class ProfilePhotoService(IdentityService identity, IProfilePhotoStorage storage, IProfilePhotoValidator validator)
{
    public const int MaximumBytes = 10 * 1024 * 1024;
    public async Task<ProfilePhoto?> ReadAsync(CancellationToken ct)
    {
        var account = await identity.GetMeAsync(ct);
        var bytes = await storage.ReadAsync(account.Id, ct);
        return bytes is null ? null : new(bytes, ContentType(bytes));
    }
    public async Task ReplaceAsync(Stream input, CancellationToken ct)
        => await ReplaceAsync(input, new(), ct);
    public async Task ReplaceAsync(Stream input, ProfilePhotoTransform transform, CancellationToken ct)
    {
        var account = await identity.GetMeAsync(ct);
        transform.Validate();
        using var buffer = new MemoryStream();
        var chunk = new byte[8192]; int read;
        while ((read = await input.ReadAsync(chunk, ct)) > 0)
        {
            if (buffer.Length + read > MaximumBytes) throw new ProfilePhotoException("PhotoTooLarge");
            buffer.Write(chunk, 0, read);
        }
        var bytes = buffer.ToArray();
        _ = ContentType(bytes); // Validate completely before touching the previous file.
        var normalized = await validator.NormalizeAsync(bytes, transform, ct);
        await storage.ReplaceAsync(account.Id, normalized, ct);
    }
    public async Task DeleteAsync(CancellationToken ct)
    {
        var account = await identity.GetMeAsync(ct);
        await storage.DeleteAsync(account.Id, ct);
    }

    // MIME detection is separate from the real raster decoder used before any write.
    private static string ContentType(ReadOnlySpan<byte> data)
    {
        if (data.Length is 0 or > MaximumBytes) throw Invalid();
        if (data.Length >= 8 && data[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return "image/png";
        if (data.Length >= 3 && data[0] == 255 && data[1] == 216 && data[2] == 255) return "image/jpeg";
        if (data.Length >= 12 && data[..4].SequenceEqual("RIFF"u8) && data.Slice(8, 4).SequenceEqual("WEBP"u8)) return "image/webp";
        throw Invalid();
    }
    private static ProfilePhotoException Invalid() => new("InvalidPhoto");
}
