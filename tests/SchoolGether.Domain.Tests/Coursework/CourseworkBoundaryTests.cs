using SchoolGether.Domain.Coursework;

namespace SchoolGether.Domain.Tests.Coursework;

public sealed class CourseworkBoundaryTests
{
    [Fact]
    public void Repeating_the_same_submit_key_does_not_change_the_submission()
    {
        var deadline = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
        var submission = CourseworkSubmission.Create(1, 9, 7, "Resposta", deadline.AddMinutes(-1));
        var key = Guid.NewGuid();
        submission.Submit(1, key, deadline, deadline);
        submission.Submit(1, key, deadline, deadline.AddHours(1));
        Assert.False(submission.IsLate);
        Assert.Equal(deadline, submission.SubmittedAt);
        Assert.Equal(2, submission.RowVersion);
        Assert.Throws<CourseworkException>(() => submission.Submit(2, Guid.NewGuid(), deadline, deadline.AddHours(1)));
    }

    [Theory]
    [InlineData(DateTimeKind.Local)]
    [InlineData(DateTimeKind.Unspecified)]
    public void Task_rejects_deadlines_without_utc_kind(DateTimeKind kind)
    {
        var due = DateTime.SpecifyKind(new DateTime(2026, 12, 10, 12, 0, 0), kind);
        Assert.Throws<CourseworkException>(() => CourseworkTask.Create(1, 2, Guid.NewGuid(), 3, 4, 5, "2026/2027", "Título", "Instruções", due, "hash", DateTime.UtcNow));
    }
}
