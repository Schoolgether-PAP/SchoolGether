using SchoolGether.Application.Identity;
using SkiaSharp;

namespace SchoolGether.Infrastructure.Identity;

// Registered once: only one native decode across requests on the 256 MB demonstration host.
public sealed class ProfilePhotoValidator : IProfilePhotoValidator
{
    private readonly SemaphoreSlim gate = new(1, 1);

    public async Task ValidateAsync(byte[] bytes, CancellationToken ct)
    {
        await gate.WaitAsync(ct);
        try
        {
            ct.ThrowIfCancellationRequested();
            using var input = new MemoryStream(bytes, writable: false);
            using var codec = SKCodec.Create(input);
            if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Png or SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Webp))
                throw Invalid();
            var info = codec.Info;
            if (info.Width is <= 0 or > 4096 || info.Height is <= 0 or > 4096 ||
                (long)info.Width * info.Height > 16_000_000 || codec.FrameCount > 1)
                throw Invalid();
            // Fixed RGBA buffer, at most 64 MB; check dimensions before allocating pixels.
            var output = new SKImageInfo(info.Width, info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using var bitmap = new SKBitmap();
            if (!bitmap.TryAllocPixels(output) || codec.GetPixels(output, bitmap.GetPixels()) != SKCodecResult.Success)
                throw Invalid(); // Partial/incomplete native decodes must not replace the previous photo.
            ct.ThrowIfCancellationRequested();
        }
        finally { gate.Release(); }
    }

    private static ProfilePhotoException Invalid() => new("InvalidPhoto");
}
