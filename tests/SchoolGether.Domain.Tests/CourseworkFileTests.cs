using SchoolGether.Domain.Coursework;

namespace SchoolGether.Domain.Tests;
public sealed class CourseworkFileTests
{
    [Fact]
    public void Draft_attachment_can_be_replaced_and_file_only_submission_is_final()
    {
        var draft = CourseworkSubmission.Create(1, 2, 3, "", DateTime.UtcNow);
        var first = Guid.NewGuid().ToString("N"); var second = Guid.NewGuid().ToString("N");
        draft.Attach(1, Guid.NewGuid(), first, "primeiro.pdf", "application/pdf", 20, new string('A', 64), DateTime.UtcNow);
        draft.Attach(2, Guid.NewGuid(), second, "corrigido.pdf", "application/pdf", 30, new string('B', 64), DateTime.UtcNow);
        Assert.Equal("VersionConflict", Assert.Throws<CourseworkException>(() => draft.Attach(1, Guid.NewGuid(), first, "antigo.pdf", "application/pdf", 20, new string('A', 64), DateTime.UtcNow)).Code);
        draft.Submit(3, Guid.NewGuid(), DateTime.UtcNow.AddDays(1), DateTime.UtcNow);
        Assert.NotNull(draft.SubmittedAt); Assert.Equal(second, draft.FileKey);
        Assert.Equal("StateConflict", Assert.Throws<CourseworkException>(() => draft.Attach(4, Guid.NewGuid(), first, "outro.pdf", "application/pdf", 20, new string('A', 64), DateTime.UtcNow)).Code);
    }
    [Fact]
    public void Published_statement_attachment_is_fixed_and_empty_answer_cannot_be_submitted()
    {
        var t = CourseworkTask.Create(1, 2, Guid.NewGuid(), 3, 4, 5, "2026/2027", "Tarefa", "Instruções", DateTime.UtcNow.AddDays(1), new string('A', 64), DateTime.UtcNow);
        t.Attach(1, Guid.NewGuid(), Guid.NewGuid().ToString("N"), "enunciado.pdf", "application/pdf", 20, new string('A', 64), DateTime.UtcNow);
        t.Publish(2, DateTime.UtcNow);
        Assert.Equal("StateConflict", Assert.Throws<CourseworkException>(() => t.Attach(3, Guid.NewGuid(), Guid.NewGuid().ToString("N"), "novo.pdf", "application/pdf", 20, new string('A', 64), DateTime.UtcNow)).Code);
        var draft = CourseworkSubmission.Create(1, 2, 3, "", DateTime.UtcNow);
        Assert.Equal("StateConflict", Assert.Throws<CourseworkException>(() => draft.Submit(1, Guid.NewGuid(), DateTime.UtcNow, DateTime.UtcNow)).Code);
    }
}
