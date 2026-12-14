using SchoolGether.Domain.Coursework;

namespace SchoolGether.Domain.Tests.Coursework;

public sealed class CourseworkTests
{
    private static readonly DateTime Due = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
    private static CourseworkTask NewTask() => CourseworkTask.Create(1, 2, Guid.NewGuid(), 3, 4, 5, "2026/2027", "Exercício", "Responder", Due, "hash", Due.AddDays(-1));

    [Fact]
    public void Task_starts_as_draft_and_archive_blocks_changes()
    {
        var task = NewTask();
        Assert.False(task.IsPublished);
        task.Publish(1, Due);
        Assert.True(task.IsPublished);
        task.Archive(2, Due);
        Assert.Throws<CourseworkException>(() => task.Update(3, "Outro", "Texto", Due, Due));
    }

    [Fact]
    public void Submission_after_deadline_is_accepted_and_cannot_be_edited()
    {
        var submission = CourseworkSubmission.Create(1, 1, 7, "Resposta", Due);
        submission.Submit(1, Guid.NewGuid(), Due, Due.AddSeconds(1));
        Assert.True(submission.IsLate);
        Assert.Throws<CourseworkException>(() => submission.Save(2, "Alteração", Due.AddMinutes(1)));
        Assert.Equal("Resposta", submission.Text);
    }

    [Fact]
    public void Stale_version_cannot_publish_or_overwrite_draft()
    {
        var task = NewTask();
        task.Update(1, "Novo", "Texto", Due, Due);
        Assert.Throws<CourseworkException>(() => task.Publish(1, Due));
        Assert.False(task.IsPublished);
    }
}
