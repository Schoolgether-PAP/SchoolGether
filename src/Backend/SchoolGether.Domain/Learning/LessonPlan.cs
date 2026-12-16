using SchoolGether.Domain.Calendar;
namespace SchoolGether.Domain.Learning;

public sealed class LessonPlan
{
    public string? DocumentsJson { get; private set; }
    public IReadOnlyList<LessonPlanDocument> Documents => DocumentsJson is null ? [] : System.Text.Json.JsonSerializer.Deserialize<LessonPlanDocument[]>(DocumentsJson)!;
    public void SetCreationDocuments(IReadOnlyList<LessonPlanDocument> documents)
    {
        if (Id != 0 || documents.Count > 5 || documents.Sum(x => x.Size) > 20 * 1024 * 1024) throw new CalendarException("InvalidInput");
        DocumentsJson = documents.Count == 0 ? null : System.Text.Json.JsonSerializer.Serialize(documents);
    }
    public int Id { get; private set; }
    public Guid ClientId { get; private set; }
    public int InstitutionId { get; private set; }
    public int TeacherId { get; private set; }
    public int CourseId { get; private set; }
    public int ClassId { get; private set; }
    public int UnitId { get; private set; }
    public string AcademicYear { get; private set; } = "";
    public string Title { get; private set; } = "";
    public DateOnly Date { get; private set; }
    public string? Objectives { get; private set; }
    public string? Content { get; private set; }
    public string? Resources { get; private set; }
    public string CreateHash { get; private set; } = "";
    public bool IsPublished { get; private set; }
    public bool IsArchived { get; private set; }
    public long RowVersion { get; private set; } = 1;
    public DateTime CreatedAt { get; private set; }
    public DateTime? UpdatedAt { get; private set; }
    private LessonPlan() { }
    public static LessonPlan Create(int tenant, int teacher, Guid key, int course, int group, int unit, string year, string title, DateOnly date, string? objectives, string? content, string? resources, string hash, DateTime now, bool isPublished = false)
    {
        if (key == Guid.Empty || course <= 0 || group <= 0 || unit <= 0) throw new CalendarException("InvalidInput");
        var p = new LessonPlan { InstitutionId = tenant, TeacherId = teacher, ClientId = key, CourseId = course, ClassId = group, UnitId = unit, AcademicYear = year, CreateHash = hash, CreatedAt = now, IsPublished = isPublished };
        p.Fields(title, date, objectives, content, resources); return p;
    }
    public void Update(long version, string title, DateOnly date, string? objectives, string? content, string? resources, DateTime now, bool? isPublished = null)
    { Check(version); if (IsArchived) throw new CalendarException("StateConflict"); Fields(title, date, objectives, content, resources); if (isPublished.HasValue) IsPublished = isPublished.Value; Touch(now); }
    public void Archive(long version, DateTime now) { Check(version); if (IsArchived) throw new CalendarException("StateConflict"); IsArchived = true; Touch(now); }
    private void Check(long version) { if (version != RowVersion) throw new CalendarException("VersionConflict"); }
    private void Touch(DateTime now) { RowVersion++; UpdatedAt = now; }
    private void Fields(string title, DateOnly date, string? objectives, string? content, string? resources)
    { if (string.IsNullOrWhiteSpace(title) || title.Length > 200 || date == default || objectives?.Length > 4000 || content?.Length > 8000 || resources?.Length > 4000) throw new CalendarException("InvalidInput"); Title = title.Trim(); Date = date; Objectives = objectives?.Trim(); Content = content?.Trim(); Resources = resources?.Trim(); }
}
public sealed record LessonPlanDocument(Guid Id, string Key, string Name, string ContentType, long Size, string Hash);
