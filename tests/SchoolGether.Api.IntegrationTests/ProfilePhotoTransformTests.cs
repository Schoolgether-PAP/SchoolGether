using SchoolGether.Application.Identity;
using SchoolGether.Infrastructure.Identity;
using SkiaSharp;

namespace SchoolGether.Api.IntegrationTests;

public sealed class ProfilePhotoTransformTests
{
    [Fact]
    public async Task Crop_position_and_fit_padding_match_the_preview_geometry()
    {
        var validator = new ProfilePhotoValidator();
        var source = Image(SKEncodedImageFormat.Png);
        using var left = SKBitmap.Decode(await validator.NormalizeAsync(source, new("crop", 1, 0, .5), default));
        using var right = SKBitmap.Decode(await validator.NormalizeAsync(source, new("crop", 1, 1, .5), default));
        AssertRed(left.GetPixel(256, 256)); AssertBlue(right.GetPixel(256, 256));
        using var fit = SKBitmap.Decode(await validator.NormalizeAsync(source, new("fit"), default));
        Assert.Equal(0, fit.GetPixel(256, 10).Alpha);
        AssertRed(fit.GetPixel(100, 256)); AssertBlue(fit.GetPixel(400, 256));
        using var zoomed = SKBitmap.Decode(await validator.NormalizeAsync(source, new("fit", 2, 1, .5), default));
        AssertBlue(zoomed.GetPixel(256, 256)); Assert.Equal(255, zoomed.GetPixel(256, 10).Alpha);
    }

    [Fact]
    public async Task Exif_orientation_is_applied_before_fitting_and_removed_from_output()
    {
        var jpeg = Image(SKEncodedImageFormat.Jpeg);
        byte[] exif = [255,225,0,34,69,120,105,102,0,0,73,73,42,0,8,0,0,0,1,0,18,1,3,0,1,0,0,0,6,0,0,0,0,0,0,0];
        var source = jpeg[..2].Concat(exif).Concat(jpeg[2..]).ToArray();
        using (var codec = SKCodec.Create(new MemoryStream(source))) Assert.Equal(SKEncodedOrigin.RightTop, codec.EncodedOrigin);
        var bytes = await new ProfilePhotoValidator().NormalizeAsync(source, new("fit"), default);
        using var result = SKBitmap.Decode(bytes);
        AssertRed(result.GetPixel(256, 100)); AssertBlue(result.GetPixel(256, 400));
        Assert.Equal(0, result.GetPixel(10, 256).Alpha);
        using var normalized = SKCodec.Create(new MemoryStream(bytes));
        Assert.Equal(SKEncodedOrigin.TopLeft, normalized.EncodedOrigin);
    }

    [Fact]
    public async Task Dimensions_are_checked_before_a_large_full_png_decode()
    {
        using var bitmap = new SKBitmap(6000, 3000); bitmap.Erase(SKColors.White);
        using var image = SKImage.FromBitmap(bitmap); using var encoded = image.Encode(SKEncodedImageFormat.Png, 100);
        var failure = await Assert.ThrowsAsync<ProfilePhotoException>(() => new ProfilePhotoValidator().NormalizeAsync(encoded.ToArray(), new(), default));
        Assert.Equal("InvalidPhoto", failure.Code);
    }

    private static byte[] Image(SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(100, 50); using var canvas = new SKCanvas(bitmap);
        canvas.Clear(SKColors.Red); using var paint = new SKPaint { Color = SKColors.Blue };
        canvas.DrawRect(50, 0, 50, 50, paint);
        using var image = SKImage.FromBitmap(bitmap); using var encoded = image.Encode(format, 95); return encoded.ToArray();
    }
    private static void AssertRed(SKColor color) { Assert.True(color.Red > 200); Assert.True(color.Blue < 40); }
    private static void AssertBlue(SKColor color) { Assert.True(color.Blue > 200); Assert.True(color.Red < 40); }
}
