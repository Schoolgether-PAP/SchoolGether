using System.IO.Compression;
using Microsoft.Extensions.Configuration;
using SchoolGether.Domain.Learning;
using SchoolGether.Infrastructure.Learning;

namespace SchoolGether.Api.IntegrationTests;

public sealed class LearningFileStorageTests : IDisposable
{
    readonly string root = Path.Combine(Path.GetTempPath(), "schoolgether-learning-files-" + Guid.NewGuid().ToString("N"));
    LearningFileStorage Storage(bool enabled = true) => new(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["LearningFiles:Enabled"] = enabled.ToString(), ["LearningFiles:Root"] = root }).Build());

    [Theory]
    [InlineData("../ficha.pdf")]
    [InlineData("pasta\\ficha.pdf")]
    [InlineData("ficha.pdf:stream")]
    [InlineData("ficha.svg")]
    [InlineData("ficha.html")]
    [InlineData("ficha.docm")]
    [InlineData("ficha.xls")]
    [InlineData("ficha.pdf\n")]
    public async Task Rejects_unsafe_names_and_formats_without_creating_a_file(string name)
    {
        using var content = new MemoryStream(LearningMaterialFilesHttpTests.Pdf);
        Assert.Equal("InvalidFile", (await Assert.ThrowsAsync<LearningMaterialException>(() => Storage().SaveAsync(name, content, default))).Code);
        Assert.False(Directory.Exists(root));
    }

    [Fact]
    public async Task Enforces_actual_bytes_and_cleans_failed_uploads()
    {
        using var bytes = new MemoryStream(new byte[10 * 1024 * 1024 + 1]);
        Assert.Equal("FileTooLarge", (await Assert.ThrowsAsync<LearningMaterialException>(() => Storage().SaveAsync("ficha.pdf", bytes, default))).Code);
        Assert.Empty(Directory.GetFiles(root));
        using var fake = new MemoryStream("<html>not a PDF</html>"u8.ToArray());
        Assert.Equal("InvalidFile", (await Assert.ThrowsAsync<LearningMaterialException>(() => Storage().SaveAsync("ficha.pdf", fake, default))).Code);
        Assert.Empty(Directory.GetFiles(root));
    }

    [Fact]
    public async Task Accepts_exact_limit_and_roundtrips_under_an_unpredictable_name()
    {
        var data = new byte[10 * 1024 * 1024]; LearningMaterialFilesHttpTests.Pdf.CopyTo(data, 0);
        using var content = new MemoryStream(data);
        var saved = await Storage().SaveAsync("ficha.pdf", content, default);
        Assert.Equal(data.Length, saved.Size); Assert.Equal(32, saved.Key.Length);
        await using var read = await Storage().OpenAsync(saved.Key, default);
        using var actual = new MemoryStream(); await read.CopyToAsync(actual);
        Assert.Equal(data, actual.ToArray());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Office_structure_is_checked_and_macros_are_rejected(bool macro)
    {
        using var content = new MemoryStream();
        using (var zip = new ZipArchive(content, ZipArchiveMode.Create, true))
        {
            using (var writer = new StreamWriter(zip.CreateEntry("[Content_Types].xml").Open())) writer.Write("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Override PartName=\"/word/document.xml\" ContentType=\"" + (macro ? "application/vnd.ms-word.document.macroEnabled.main+xml" : "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml") + "\"/></Types>");
            using (var writer = new StreamWriter(zip.CreateEntry("word/document.xml").Open())) writer.Write("<document />");
        }
        content.Position = 0;
        if (macro) Assert.Equal("InvalidFile", (await Assert.ThrowsAsync<LearningMaterialException>(() => Storage().SaveAsync("ficha.docx", content, default))).Code);
        else Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document", (await Storage().SaveAsync("ficha.docx", content, default)).ContentType);
    }

    [Fact]
    public async Task Disabled_feature_never_writes_to_disk()
    {
        using var content = new MemoryStream(LearningMaterialFilesHttpTests.Pdf);
        Assert.Equal("FilesDisabled", (await Assert.ThrowsAsync<LearningMaterialException>(() => Storage(false).SaveAsync("ficha.pdf", content, default))).Code);
        Assert.False(Directory.Exists(root));
    }

    [Fact]
    public async Task Xml_escaped_macro_content_type_is_rejected()
    {
        using var content = new MemoryStream();
        using (var zip = new ZipArchive(content, ZipArchiveMode.Create, true))
        {
            using (var writer = new StreamWriter(zip.CreateEntry("[Content_Types].xml").Open())) writer.Write("<Types xmlns=\"http://schemas.openxmlformats.org/package/2006/content-types\"><Override PartName=\"/word/document.xml\" ContentType=\"application/vnd.ms-word.document.macro&#69;nabled.main+xml\"/></Types>");
            using (var writer = new StreamWriter(zip.CreateEntry("word/document.xml").Open())) writer.Write("<document />");
        }
        content.Position = 0;
        Assert.Equal("InvalidFile", (await Assert.ThrowsAsync<LearningMaterialException>(() => Storage().SaveAsync("ficha.docx", content, default))).Code);
    }

    [Fact]
    public async Task Manifest_limits_apply_to_actual_expansion_not_only_zip_metadata()
    {
        using var content = new MemoryStream();
        using (var zip = new ZipArchive(content, ZipArchiveMode.Create, true))
        {
            using (var writer = new StreamWriter(zip.CreateEntry("[Content_Types].xml").Open())) writer.Write(new string(' ', 512 * 1024));
            using (var writer = new StreamWriter(zip.CreateEntry("word/document.xml").Open())) writer.Write("<document />");
        }
        var bytes = content.ToArray();
        for (var i = 0; i < bytes.Length - 46; i++)
            if (BitConverter.ToUInt32(bytes, i) == 0x02014b50 && System.Text.Encoding.UTF8.GetString(bytes, i + 46, BitConverter.ToUInt16(bytes, i + 28)) == "[Content_Types].xml") BitConverter.GetBytes(64).CopyTo(bytes, i + 24);
        using var forged = new MemoryStream(bytes);
        Assert.Equal("InvalidFile", (await Assert.ThrowsAsync<LearningMaterialException>(() => Storage().SaveAsync("ficha.docx", forged, default))).Code);
    }

    public void Dispose()
    {
        var absolute = Path.GetFullPath(root);
        if (Path.GetDirectoryName(absolute) != Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.GetTempPath())) || !Path.GetFileName(absolute).StartsWith("schoolgether-learning-files-", StringComparison.Ordinal)) throw new InvalidOperationException("UnsafeTestCleanup");
        if (Directory.Exists(absolute)) Directory.Delete(absolute, true);
    }
}
