using SchoolGether.Application.Identity;
using SkiaSharp;

namespace SchoolGether.Infrastructure.Identity;

// Registered once: only one native decode across requests on the 256 MB demonstration host.
public sealed class ProfilePhotoValidator : IProfilePhotoValidator
{
    private readonly SemaphoreSlim gate = new(1, 1);
    public async Task ValidateAsync(byte[] bytes, CancellationToken ct) => _ = await NormalizeAsync(bytes, new(), ct);

    public async Task<byte[]> NormalizeAsync(byte[] bytes, ProfilePhotoTransform transform, CancellationToken ct)
    {
        transform.Validate();
        await gate.WaitAsync(ct);
        try
        {
            ct.ThrowIfCancellationRequested();
            using var input = new MemoryStream(bytes, writable: false);
            using var codec = SKCodec.Create(input);
            if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Png or SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Webp)) throw Invalid();
            var info = codec.Info;
            if (info.Width is <= 0 or > 8192 || info.Height is <= 0 or > 8192 || (long)info.Width * info.Height > 40_000_000 || codec.FrameCount > 1) throw Invalid();
            // JPEG/WebP codecs may subsample before allocating. PNG must fit the bounded full decode.
            var sampled = codec.GetScaledDimensions(Math.Min(1f, 2048f / Math.Max(info.Width, info.Height)));
            if ((long)sampled.Width * sampled.Height > 16_000_000) throw Invalid();
            var output = new SKImageInfo(sampled.Width, sampled.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
            using var bitmap = new SKBitmap();
            if (!bitmap.TryAllocPixels(output) || codec.GetPixels(output, bitmap.GetPixels()) != SKCodecResult.Success) throw Invalid();
            ct.ThrowIfCancellationRequested();
            var w = bitmap.Width; var h = bitmap.Height;
            var rotated = (int)codec.EncodedOrigin >= 5;
            var width = rotated ? h : w; var height = rotated ? w : h;
            var scale = (transform.Mode == "crop" ? Math.Max(512d / width, 512d / height) : Math.Min(512d / width, 512d / height)) * transform.Zoom;
            using var target = new SKBitmap(512, 512, SKColorType.Rgba8888, SKAlphaType.Premul);
            using (var canvas = new SKCanvas(target))
            {
                canvas.Clear(SKColors.Transparent);
                canvas.Translate((float)((512 - width * scale) * transform.X), (float)((512 - height * scale) * transform.Y));
                canvas.Scale((float)scale);
                var matrix = codec.EncodedOrigin switch
                {
                    SKEncodedOrigin.TopRight => Matrix(-1, 0, w, 0, 1, 0),
                    SKEncodedOrigin.BottomRight => Matrix(-1, 0, w, 0, -1, h),
                    SKEncodedOrigin.BottomLeft => Matrix(1, 0, 0, 0, -1, h),
                    SKEncodedOrigin.LeftTop => Matrix(0, 1, 0, 1, 0, 0),
                    SKEncodedOrigin.RightTop => Matrix(0, -1, h, 1, 0, 0),
                    SKEncodedOrigin.RightBottom => Matrix(0, -1, h, -1, 0, w),
                    SKEncodedOrigin.LeftBottom => Matrix(0, 1, 0, -1, 0, w),
                    _ => SKMatrix.Identity
                };
                canvas.Concat(matrix);
                using var image = SKImage.FromBitmap(bitmap);
                canvas.DrawImage(image, 0, 0, new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear));
            }
            using var normalized = SKImage.FromBitmap(target);
            using var encoded = normalized.Encode(SKEncodedImageFormat.Webp, 90);
            ct.ThrowIfCancellationRequested();
            return encoded?.ToArray() ?? throw Invalid();
        }
        finally { gate.Release(); }
    }
    private static SKMatrix Matrix(float a, float b, float c, float d, float e, float f) => new() { ScaleX = a, SkewX = b, TransX = c, SkewY = d, ScaleY = e, TransY = f, Persp2 = 1 };
    private static ProfilePhotoException Invalid() => new("InvalidPhoto");
}
