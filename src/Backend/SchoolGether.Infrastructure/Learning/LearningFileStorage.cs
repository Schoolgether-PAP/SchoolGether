using System.IO.Compression;
using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;
using System.Xml;
using System.Xml.Linq;
using Microsoft.Extensions.Configuration;
using SchoolGether.Application.Learning;
using SchoolGether.Domain.Learning;

namespace SchoolGether.Infrastructure.Learning;

public sealed class LearningFileStorage(IConfiguration configuration) : ILearningFileStorage
{
    public const long MaximumBytes = 10 * 1024 * 1024;
    static readonly SemaphoreSlim Slots = new(2);
    readonly ConcurrentDictionary<string, byte> active = new();
    public bool Enabled => configuration.GetValue<bool>("LearningFiles:Enabled");

    string PathFor(string key)
    {
        if (!Enabled) throw new LearningMaterialException("FilesDisabled");
        var root = configuration["LearningFiles:Root"];
        if (string.IsNullOrWhiteSpace(root) || !Path.IsPathFullyQualified(root) || Path.TrimEndingDirectorySeparator(root) == Path.GetPathRoot(root))
            throw new LearningMaterialException("FileUnavailable");
        root = Path.GetFullPath(root);
        for (var folder = new DirectoryInfo(root); folder is not null; folder = folder.Parent)
            if (folder.Exists && folder.Attributes.HasFlag(FileAttributes.ReparsePoint)) throw new LearningMaterialException("FileUnavailable");
        if (key.Length != 32 || key.Any(c => !char.IsAsciiHexDigit(c))) throw new LearningMaterialException("FileUnavailable");
        Directory.CreateDirectory(root);
        var path = Path.Combine(root, key);
        if (File.Exists(path) && File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) throw new LearningMaterialException("FileUnavailable");
        return path;
    }

    public async Task<PreparedLearningFile> SaveAsync(string name, Stream content, CancellationToken ct)
    {
        if (!Enabled) throw new LearningMaterialException("FilesDisabled");
        ValidateName(name);
        await Slots.WaitAsync(ct);
        var key = Guid.NewGuid().ToString("N");
        active.TryAdd(key, 0);
        string? path = null;
        try
        {
            path = PathFor(key);
            await using var target = new FileStream(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, FileOptions.Asynchronous);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[81920]; long size = 0; int count;
            while ((count = await content.ReadAsync(buffer, ct)) != 0)
            {
                size += count;
                if (size > MaximumBytes) throw new LearningMaterialException("FileTooLarge");
                hash.AppendData(buffer, 0, count);
                await target.WriteAsync(buffer.AsMemory(0, count), ct);
            }
            if (size == 0) throw new LearningMaterialException("InvalidFile");
            await target.FlushAsync(ct); target.Position = 0;
            var type = ValidateContent(target, name);
            return new(key, name, type, size, Convert.ToHexString(hash.GetHashAndReset()));
        }
        catch
        {
            active.TryRemove(key, out _);
            if (path is not null) File.Delete(path);
            throw;
        }
        finally { Slots.Release(); }
    }

    public static void ValidateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 180 || name != name.Trim() || name.IndexOfAny(['/', '\\', ':', '\0']) >= 0 || name.Any(char.IsControl) || name.StartsWith('.') || name.EndsWith('.'))
            throw new LearningMaterialException("InvalidFile");
        if (Path.GetExtension(name).ToLowerInvariant() is not (".pdf" or ".docx" or ".xlsx" or ".pptx" or ".png" or ".jpg" or ".jpeg" or ".webp"))
            throw new LearningMaterialException("InvalidFile");
    }

    static string ValidateContent(Stream stream, string name)
    {
        Span<byte> header = stackalloc byte[12]; var read = stream.Read(header); stream.Position = 0;
        var ext = Path.GetExtension(name).ToLowerInvariant();
        // Signature checks deliberately ignore the supplied MIME type.
        if (ext == ".pdf" && read >= 5 && header[..5].SequenceEqual("%PDF-"u8)) return "application/pdf";
        if (ext == ".png" && read >= 8 && header[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) return "image/png";
        if (ext is ".jpg" or ".jpeg" && read >= 3 && header[0] == 255 && header[1] == 216 && header[2] == 255) return "image/jpeg";
        if (ext == ".webp" && read == 12 && header[..4].SequenceEqual("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8)) return "image/webp";
        if (ext is not (".docx" or ".xlsx" or ".pptx")) throw new LearningMaterialException("InvalidFile");
        try
        {
            using var zip = new ZipArchive(stream, ZipArchiveMode.Read, true);
            var part = ext switch { ".docx" => "word/document.xml", ".xlsx" => "xl/workbook.xml", _ => "ppt/presentation.xml" };
            if (zip.Entries.Count > 2000 || zip.GetEntry("[Content_Types].xml") is null || zip.GetEntry(part) is null) throw new LearningMaterialException("InvalidFile");
            long expanded = 0;
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string? manifestText = null;
            foreach (var entry in zip.Entries)
            {
                if (!names.Add(entry.FullName) || entry.Length > 50 * 1024 * 1024 || entry.FullName.Contains("..", StringComparison.Ordinal) || entry.FullName.Contains('\\') || entry.FullName.StartsWith('/') || entry.FullName.Contains("vbaProject", StringComparison.OrdinalIgnoreCase) || entry.FullName.Contains("activeX", StringComparison.OrdinalIgnoreCase) || entry.FullName.Contains("embeddings/", StringComparison.OrdinalIgnoreCase))
                    throw new LearningMaterialException("InvalidFile");
                var inspectXml = entry.FullName == "[Content_Types].xml" || entry.FullName.EndsWith(".rels", StringComparison.OrdinalIgnoreCase);
                using var input = entry.Open();
                using var xmlBytes = inspectXml ? new MemoryStream() : null;
                var buffer = new byte[81920]; long actual = 0; int count;
                while ((count = input.Read(buffer)) != 0)
                {
                    actual += count; expanded += count;
                    if (actual > entry.Length || expanded > 50 * 1024 * 1024 || inspectXml && actual > 256 * 1024) throw new LearningMaterialException("InvalidFile");
                    xmlBytes?.Write(buffer, 0, count);
                }
                if (actual != entry.Length) throw new LearningMaterialException("InvalidFile");
                if (xmlBytes is not null)
                {
                    xmlBytes.Position = 0;
                    using var xmlReader = XmlReader.Create(xmlBytes, new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 256 * 1024 });
                    var xml = XDocument.Load(xmlReader);
                    foreach (var attribute in xml.Descendants().Attributes())
                        if (attribute.Value.Contains("macroEnabled", StringComparison.OrdinalIgnoreCase) || attribute.Value.Contains("vbaProject", StringComparison.OrdinalIgnoreCase) || attribute.Value.Contains("activeX", StringComparison.OrdinalIgnoreCase) || attribute.Value.Contains("oleObject", StringComparison.OrdinalIgnoreCase)) throw new LearningMaterialException("InvalidFile");
                    if (entry.FullName == "[Content_Types].xml") manifestText = xml.ToString();
                }
            }
            XNamespace ns = "http://schemas.openxmlformats.org/package/2006/content-types";
            var manifest = XDocument.Parse(manifestText ?? throw new LearningMaterialException("InvalidFile"));
            var expectedType = ext switch { ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document.main+xml", ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml", _ => "application/vnd.openxmlformats-officedocument.presentationml.presentation.main+xml" };
            if (manifest.Root?.Name != ns + "Types" || !manifest.Root.Elements(ns + "Override").Any(x => (string?)x.Attribute("PartName") == "/" + part && (string?)x.Attribute("ContentType") == expectedType)) throw new LearningMaterialException("InvalidFile");
            return ext switch { ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document", ".xlsx" => "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", _ => "application/vnd.openxmlformats-officedocument.presentationml.presentation" };
        }
        catch (Exception e) when (e is InvalidDataException or IOException or OverflowException or XmlException) { throw new LearningMaterialException("InvalidFile"); }
    }

    public Task<Stream> OpenAsync(string key, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        try { return Task.FromResult<Stream>(new FileStream(PathFor(key), FileMode.Open, FileAccess.Read, FileShare.Read, 81920, FileOptions.Asynchronous)); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { throw new LearningMaterialException("FileUnavailable"); }
    }
    public Task DeleteAsync(string key, CancellationToken ct) { ct.ThrowIfCancellationRequested(); File.Delete(PathFor(key)); return Task.CompletedTask; }
    public void Release(string key) => active.TryRemove(key, out _);
    internal bool IsActive(string key) => active.ContainsKey(key);
    internal IEnumerable<string> OrphanCandidates(DateTime before)
    {
        if (!Enabled) yield break;
        var root = Path.GetDirectoryName(PathFor(new string('0', 32)))!;
        foreach (var path in Directory.EnumerateFiles(root))
        {
            var name = Path.GetFileName(path);
            if (name.Length == 32 && name.All(char.IsAsciiHexDigit) && !IsActive(name) && File.GetLastWriteTimeUtc(path) < before) yield return name;
        }
    }
}
