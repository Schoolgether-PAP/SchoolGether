using SchoolGether.Domain.Learning;

namespace SchoolGether.Domain.Tests;

public sealed class LearningMaterialFileTests
{
    static LearningMaterial Material() => LearningMaterial.Create(1, 2, Guid.NewGuid(), 3, 4, 5, "2026/2027", "Ficha", null, null, false, new string('A', 64), DateTime.UtcNow);
    [Fact]
    public void Attachment_is_versioned_immutable_and_preserved_when_archived()
    {
        var material = Material(); var key = Guid.NewGuid().ToString("N");
        material.Attach(1, Guid.NewGuid(), key, "ficha.pdf", "application/pdf", 42, new string('A', 64), DateTime.UtcNow);
        Assert.Equal(2, material.RowVersion); Assert.Equal(key, material.FileKey);
        Assert.Equal("FileAlreadyAttached", Assert.Throws<LearningMaterialException>(() => material.Attach(2, Guid.NewGuid(), Guid.NewGuid().ToString("N"), "outro.pdf", "application/pdf", 42, new string('B', 64), DateTime.UtcNow)).Code);
        material.Archive(2, DateTime.UtcNow);
        Assert.Equal(key, material.FileKey); Assert.Equal(42, material.FileSize);
    }
    [Fact]
    public void Stale_version_and_oversize_file_do_not_change_material()
    {
        var material = Material();
        Assert.Equal("VersionConflict", Assert.Throws<LearningMaterialException>(() => material.Attach(0, Guid.NewGuid(), Guid.NewGuid().ToString("N"), "ficha.pdf", "application/pdf", 42, new string('A', 64), DateTime.UtcNow)).Code);
        Assert.Equal("InvalidFile", Assert.Throws<LearningMaterialException>(() => material.Attach(1, Guid.NewGuid(), Guid.NewGuid().ToString("N"), "ficha.pdf", "application/pdf", 10 * 1024 * 1024 + 1, new string('A', 64), DateTime.UtcNow)).Code);
        Assert.Null(material.FileKey); Assert.Equal(1, material.RowVersion);
    }
}
