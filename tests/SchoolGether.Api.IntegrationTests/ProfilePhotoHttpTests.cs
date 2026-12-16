using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using SchoolGether.Contracts.Identity;
using SchoolGether.Application.Institutions;
using SkiaSharp;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SchoolGether.Application.Identity;

namespace SchoolGether.Api.IntegrationTests;

public sealed class ProfilePhotoHttpTests
{
    // Static genuine PNG generated independently with Windows GDI+, including valid CRCs.
    private static readonly byte[] Png = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAAAXNSR0IArs4c6QAAAARnQU1BAACxjwv8YQUAAAAJcEhZcwAADsMAAA7DAcdvqGQAAAANSURBVBhXY2Bg+P8fAAMCAf/Jsq3uAAAAAElFTkSuQmCC");
    private const string Path = "/api/v1/identity/photo";

    [Fact]
    public async Task Upload_up_to_ten_MB_is_normalized_and_invalid_resize_options_preserve_it()
    {
        await using var factory = new IdentityFactory(); await factory.SeedAsync(); using var client = Client(factory);
        await Login(client, "teacher-a@example.test");
        var padded = new byte[10 * 1024 * 1024]; Png.CopyTo(padded, 0);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync(Path + "?mode=fit&zoom=1&x=0.5&y=0.5", new ByteArrayContent(padded))).StatusCode);
        var saved = await client.GetByteArrayAsync(Path);
        using var normalized = SKBitmap.Decode(saved);
        Assert.Equal(512, normalized.Width); Assert.Equal(512, normalized.Height);
        Assert.True(saved.Length < 1024 * 1024);
        foreach (var query in new[] { "mode=stretch", "zoom=0", "zoom=9", "x=-1", "y=2", "zoom=NaN" })
        {
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsync(Path + "?" + query, new ByteArrayContent(Png))).StatusCode);
            Assert.Equal(saved, await client.GetByteArrayAsync(Path));
        }
    }

    [Fact]
    public async Task Concurrent_upload_is_rejected_before_body_is_read_and_admission_recovers()
    {
        var validator = new GatedValidator();
        var observed = new RejectBodyReadFilter();
        await using var factory = new IdentityFactory(); await factory.SeedAsync();
        using var configured = factory.WithWebHostBuilder(builder => builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IProfilePhotoValidator>();
            services.AddSingleton<IProfilePhotoValidator>(validator);
            services.AddSingleton<IStartupFilter>(observed);
        }));
        using var owner = configured.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        using var other = configured.CreateClient(new() { BaseAddress = new Uri("https://localhost") });
        await Login(owner, "teacher-a@example.test"); await Login(other, "student-b@example.test");
        var active = owner.PutAsync(Path, new ByteArrayContent(Png));
        await validator.Entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Put, Path) { Content = new ByteArrayContent(Png) };
            request.Headers.Add("X-Test-Observe-Body", "true");
            using var rejected = await other.SendAsync(request);
            Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
            Assert.Equal(TimeSpan.FromSeconds(60), rejected.Headers.RetryAfter?.Delta);
            Assert.False(observed.Body.ReadAttempted);
        }
        finally { validator.Release.TrySetResult(); }
        using var completed = await active;
        Assert.Equal(HttpStatusCode.NoContent, completed.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await other.PutAsync(Path, new ByteArrayContent(Png))).StatusCode);
    }

    [Theory]
    [InlineData("platform@example.test")]
    [InlineData("admin-a@example.test")]
    [InlineData("teacher-a@example.test")]
    [InlineData("student-a@example.test")]
    public async Task Each_role_can_persist_read_and_delete_only_their_own_photo(string email)
    {
        await using var factory = new IdentityFactory(); await factory.SeedAsync();
        using var owner = Client(factory); await Login(owner, email);
        Assert.Equal(HttpStatusCode.NotFound, (await owner.GetAsync(Path)).StatusCode);
        using var content = new ByteArrayContent(Png); content.Headers.ContentType = new("image/png");
        Assert.Equal(HttpStatusCode.NoContent, (await owner.PutAsync(Path, content)).StatusCode);
        // A separate HTTP client/session must see persisted bytes, not a local browser preview.
        using var reconnected = Client(factory); await Login(reconnected, email);
        using var read = await reconnected.GetAsync(Path);
        Assert.Equal(HttpStatusCode.OK, read.StatusCode);
        Assert.Equal("image/webp", read.Content.Headers.ContentType?.MediaType);
        Assert.True(read.Headers.CacheControl?.NoStore);
        var saved = await read.Content.ReadAsByteArrayAsync();
        using var normalized = SKBitmap.Decode(saved); Assert.Equal(512, normalized.Width); Assert.Equal(512, normalized.Height);
        using var other = Client(factory); await Login(other, "student-b@example.test");
        Assert.Equal(HttpStatusCode.NotFound, (await other.GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await other.DeleteAsync(Path)).StatusCode);
        Assert.Equal(saved, await reconnected.GetByteArrayAsync(Path));
        Assert.Equal(HttpStatusCode.NoContent, (await owner.DeleteAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await reconnected.GetAsync(Path)).StatusCode);
    }

    [Fact]
    public async Task Corrupted_pixel_stream_preserves_previous_photo()
    {
        await using var factory = new IdentityFactory(); await factory.SeedAsync(); using var client = Client(factory);
        await Login(client, "teacher-a@example.test");
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync(Path, new ByteArrayContent(Png))).StatusCode);
        var saved = await client.GetByteArrayAsync(Path);
        var corrupted = (byte[])Png.Clone();
        var idat = corrupted.AsSpan().IndexOf("IDAT"u8);
        corrupted[idat + 4] = 0; // Complete PNG with an invalid zlib pixel stream.
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsync(Path, new ByteArrayContent(corrupted))).StatusCode);
        Assert.Equal(saved, await client.GetByteArrayAsync(Path));
    }

    [Theory]
    [InlineData(SKEncodedImageFormat.Jpeg)]
    [InlineData(SKEncodedImageFormat.Webp)]
    public async Task Supported_raster_formats_are_decoded_and_persisted(SKEncodedImageFormat format)
    {
        using var bitmap = new SKBitmap(2, 2);
        bitmap.Erase(SKColors.CornflowerBlue);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(format, 90);
        var bytes = encoded.ToArray();
        await using var factory = new IdentityFactory(); await factory.SeedAsync(); using var client = Client(factory);
        await Login(client, "teacher-a@example.test");
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync(Path, new ByteArrayContent(bytes))).StatusCode);
        using var read = await client.GetAsync(Path);
        Assert.Equal("image/webp", read.Content.Headers.ContentType?.MediaType);
        using var normalized = SKBitmap.Decode(await read.Content.ReadAsByteArrayAsync());
        Assert.Equal(512, normalized.Width); Assert.Equal(512, normalized.Height);
    }

    [Theory]
    [InlineData("FFD8FFC00011080001000103011100021100031100FFDA000C03010002000300003F0000FFD9")]
    [InlineData("5249464612000000574542505650384C050000002F0000000000")]
    public async Task Complete_container_without_decodable_pixels_preserves_previous_photo(string hex)
    {
        await using var factory = new IdentityFactory(); await factory.SeedAsync(); using var client = Client(factory);
        await Login(client, "teacher-a@example.test");
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync(Path, new ByteArrayContent(Png))).StatusCode);
        var saved = await client.GetByteArrayAsync(Path);
        Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsync(Path, new ByteArrayContent(Convert.FromHexString(hex)))).StatusCode);
        Assert.Equal(saved, await client.GetByteArrayAsync(Path));
    }
    [Fact]
    public async Task Anonymous_photo_operations_are_rejected()
    {
        await using var factory = new IdentityFactory(); await factory.SeedAsync(); using var client = Client(factory);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsync(Path, new ByteArrayContent(Png))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync(Path)).StatusCode);
    }

    [Fact]
    public async Task Invalid_or_excessive_upload_preserves_previous_photo()
    {
        await using var factory = new IdentityFactory(); await factory.SeedAsync(); using var client = Client(factory);
        await Login(client, "teacher-a@example.test");
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync(Path, new ByteArrayContent(Png))).StatusCode);
        var saved = await client.GetByteArrayAsync(Path);
        foreach (var invalid in new[] { "<svg xmlns='http://www.w3.org/2000/svg'/>"u8.ToArray(), Png[..24], "<html>bad</html>"u8.ToArray(), Array.Empty<byte>() })
        {
            using var body = new ByteArrayContent(invalid); body.Headers.ContentType = new("image/png");
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PutAsync(Path, body)).StatusCode);
            Assert.Equal(saved, await client.GetByteArrayAsync(Path));
        }
        using var large = new ByteArrayContent(new byte[10 * 1024 * 1024 + 1]);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, (await client.PutAsync(Path, large)).StatusCode);
        Assert.Equal(saved, await client.GetByteArrayAsync(Path));
    }

    [Fact]
    public async Task A_suspended_institution_cannot_read_or_change_a_previously_uploaded_photo()
    {
        var directory = new Availability();
        await using var factory = new IdentityFactory(directory); await factory.SeedAsync(); using var client = Client(factory);
        await Login(client, "student-a@example.test");
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync(Path, new ByteArrayContent(Png))).StatusCode);
        var saved = await client.GetByteArrayAsync(Path);
        directory.Unavailable = factory.InstitutionA;
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsync(Path, new ByteArrayContent(Png))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync(Path)).StatusCode);
        directory.Unavailable = null;
        Assert.Equal(saved, await client.GetByteArrayAsync(Path));
    }

    private static HttpClient Client(IdentityFactory factory) => factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
    private static async Task Login(HttpClient client, string email)
    {
        using var response = await client.PostAsJsonAsync("/api/v1/identity/login", new LoginRequest(email, IdentityFactory.Password));
        response.EnsureSuccessStatusCode();
        var token = (await response.Content.ReadFromJsonAsync<TokenResponse>())!;
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);
    }

    private sealed class Availability : IInstitutionDirectory
    {
        public int? Unavailable;
        public Task<bool> ExistsAsync(int id, CancellationToken ct) => Task.FromResult(id != Unavailable);
        public Task<int> CreateAsync(string name, int createdBy, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class GatedValidator : IProfilePhotoValidator
    {
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<byte[]> NormalizeAsync(byte[] bytes, ProfilePhotoTransform transform, CancellationToken ct)
        {
            Entered.TrySetResult();
            await Release.Task.WaitAsync(ct);
            return bytes;
        }
    }

    private sealed class RejectBodyReadFilter : IStartupFilter
    {
        public RejectReadStream Body { get; } = new();
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use(async (context, continuation) =>
            {
                if (context.Request.Headers.ContainsKey("X-Test-Observe-Body")) context.Request.Body = Body;
                await continuation(context);
            });
            next(app);
        };
    }

    private sealed class RejectReadStream : MemoryStream
    {
        public bool ReadAttempted { get; private set; }
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            ReadAttempted = true;
            throw new InvalidOperationException("Rejected uploads must not read the body.");
        }
        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct)
        {
            ReadAttempted = true;
            throw new InvalidOperationException("Rejected uploads must not read the body.");
        }
        public override int Read(byte[] buffer, int offset, int count)
        {
            ReadAttempted = true;
            throw new InvalidOperationException("Rejected uploads must not read the body.");
        }
    }
}
