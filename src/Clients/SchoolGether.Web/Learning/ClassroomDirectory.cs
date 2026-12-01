using SchoolGether.Contracts.Learning;
namespace SchoolGether.Web.Learning;

/// <summary>Navigation is built exclusively from the contexts returned for the signed-in account.</summary>
public sealed class ClassroomDirectory
{
    public IReadOnlyList<ClassroomGroup> Classes { get; private set; } = [];
    public ClassroomGroup? Selected { get; private set; }
    public void Replace(string year, IEnumerable<LearningContextResponse> contexts)
    {
        Selected = null;
        Classes = contexts.Where(x => x.AcademicYear == year)
            .GroupBy(x => new { x.CourseId, x.ClassId, x.CourseName, x.ClassName, x.StudyYear, x.AcademicYear })
            .Select(g => new ClassroomGroup(g.Key.CourseId, g.Key.ClassId, g.Key.CourseName, g.Key.ClassName,
                g.Key.StudyYear, g.Key.AcademicYear, g.DistinctBy(x => x.UnitId).OrderBy(x => x.UnitName).ToArray()))
            .OrderBy(x => x.CourseName).ThenBy(x => x.ClassName).ToArray();
    }
    public bool Select(int courseId, int classId)
    {
        Selected = Classes.FirstOrDefault(x => x.CourseId == courseId && x.ClassId == classId);
        return Selected is not null;
    }
    public void Back() => Selected = null;
}
public sealed record ClassroomGroup(int CourseId, int ClassId, string CourseName, string ClassName,
    int StudyYear, string AcademicYear, IReadOnlyList<LearningContextResponse> Units);
