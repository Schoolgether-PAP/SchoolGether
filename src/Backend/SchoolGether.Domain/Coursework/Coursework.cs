namespace SchoolGether.Domain.Coursework;

public sealed class CourseworkException(string code) : Exception(code) { public string Code { get; } = code; }

public sealed partial class CourseworkTask
{
    public int Id { get; private set; }
    public Guid ClientId { get; private set; }
    public int InstitutionId { get; private set; }
    public int TeacherId { get; private set; }
    public int CourseId { get; private set; }
    public int ClassId { get; private set; }
    public int UnitId { get; private set; }
    public string AcademicYear { get; private set; } = "";
    public string Title { get; private set; } = "";
    public string Instructions { get; private set; } = "";
    public DateTime DueAtUtc { get; private set; }
    public string CreateHash { get; private set; } = "";
    public bool IsPublished { get; private set; }
    public bool IsArchived { get; private set; }
    public long RowVersion { get; private set; } = 1;
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    private CourseworkTask() { }
    public static CourseworkTask Create(int tenant, int teacher, Guid clientId, int course, int group, int unit, string year, string title, string instructions, DateTime due, string hash, DateTime now)
    {
        if (tenant <= 0 || teacher <= 0 || clientId == Guid.Empty || course <= 0 || group <= 0 || unit <= 0 || string.IsNullOrWhiteSpace(year)) throw new CourseworkException("InvalidInput");
        var task = new CourseworkTask { InstitutionId = tenant, TeacherId = teacher, ClientId = clientId, CourseId = course, ClassId = group, UnitId = unit, AcademicYear = year, CreateHash = hash, CreatedAt = now };
        task.Fields(title, instructions, due); return task;
    }
    public void Update(long version, string title, string instructions, DateTime due, DateTime now) { Check(version); Fields(title, instructions, due); Touch(now); }
    public void Publish(long version, DateTime now) { Check(version); if (IsPublished) throw new CourseworkException("StateConflict"); IsPublished = true; Touch(now); }
    public void Archive(long version, DateTime now) { Check(version); IsArchived = true; Touch(now); }
    private void Check(long version) { if (version != RowVersion) throw new CourseworkException("VersionConflict"); if (IsArchived) throw new CourseworkException("StateConflict"); }
    private void Touch(DateTime now) { RowVersion++; UpdatedAt = now; }
    private void Fields(string title, string instructions, DateTime due)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > 200 || string.IsNullOrWhiteSpace(instructions) || instructions.Length > 8000 || due.Kind != DateTimeKind.Utc) throw new CourseworkException("InvalidInput");
        Title = title.Trim(); Instructions = instructions.Trim(); DueAtUtc = due;
    }
}

public sealed partial class CourseworkSubmission
{
    public int Id { get; private set; }
    public int InstitutionId { get; private set; }
    public int TaskId { get; private set; }
    public int StudentId { get; private set; }
    public string Text { get; private set; } = "";
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    public DateTime? SubmittedAt { get; private set; }
    public Guid? SubmitClientId { get; private set; }
    public bool IsLate { get; private set; }
    public string? Feedback { get; private set; }
    public long RowVersion { get; private set; } = 1;
    private CourseworkSubmission() { }
    public static CourseworkSubmission Create(int tenant, int task, int student, string text, DateTime now)
    {
        if (tenant <= 0 || task <= 0 || student <= 0) throw new CourseworkException("InvalidInput");
        var result = new CourseworkSubmission { InstitutionId = tenant, TaskId = task, StudentId = student, CreatedAt = now }; result.SetText(text); return result;
    }
    public void Save(long version, string text, DateTime now) { Check(version); if (SubmittedAt is not null) throw new CourseworkException("StateConflict"); SetText(text); Touch(now); }
    public void Submit(long version, Guid clientId, DateTime due, DateTime now)
    {
        if (clientId == Guid.Empty) throw new CourseworkException("InvalidInput");
        if (SubmittedAt is not null && SubmitClientId == clientId) return;
        Check(version); if (SubmittedAt is not null || string.IsNullOrWhiteSpace(Text) && FileKey is null) throw new CourseworkException("StateConflict");
        SubmittedAt = now; SubmitClientId = clientId; IsLate = now > due; Touch(now);
    }
    public void SetFeedback(long version, string text, DateTime now)
    {
        Check(version); if (SubmittedAt is null) throw new CourseworkException("StateConflict");
        if (string.IsNullOrWhiteSpace(text) || text.Length > 8000) throw new CourseworkException("InvalidInput");
        Feedback = text.Trim(); Touch(now);
    }
    private void SetText(string text) { if (text is null || text.Length > 8000) throw new CourseworkException("InvalidInput"); Text = text.Trim(); }
    private void Check(long version) { if (version != RowVersion) throw new CourseworkException("VersionConflict"); }
    private void Touch(DateTime now) { RowVersion++; UpdatedAt = now; }
}
