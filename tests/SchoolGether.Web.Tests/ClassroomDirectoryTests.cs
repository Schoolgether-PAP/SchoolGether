using SchoolGether.Contracts.Learning;
using SchoolGether.Web.Learning;

namespace SchoolGether.Web.Tests;

public sealed class ClassroomDirectoryTests
{
    private static readonly LearningContextResponse[] Contexts = [
        new(1, "Informática", 2, "12.º INF", 3, "Programação", 3, "2026/2027"),
        new(1, "Informática", 2, "12.º INF", 4, "Bases de dados", 3, "2026/2027"),
        new(8, "Ciências", 9, "10.º A", 10, "Português", 1, "2026/2027")];

    [Fact]
    public void Cards_group_real_units_under_the_same_class_without_inventing_students()
    {
        var directory = new ClassroomDirectory();
        directory.Replace("2026/2027", Contexts);
        Assert.Equal(2, directory.Classes.Count);
        var classroom = Assert.Single(directory.Classes, x => x.ClassId == 2);
        Assert.Equal(2, classroom.Units.Count);
        Assert.Equal("Informática", classroom.CourseName);
    }

    [Fact]
    public void Selection_requires_a_context_from_the_confirmed_result_and_clears_on_reload()
    {
        var directory = new ClassroomDirectory();
        directory.Replace("2026/2027", Contexts);
        Assert.False(directory.Select(8, 2));
        Assert.Null(directory.Selected);
        Assert.True(directory.Select(1, 2));
        Assert.Equal("12.º INF", directory.Selected!.ClassName);
        directory.Replace("2027/2028", []);
        Assert.Null(directory.Selected);
        Assert.Empty(directory.Classes);
    }

    [Fact]
    public void Year_mismatch_and_duplicate_contexts_cannot_enter_the_directory()
    {
        var directory = new ClassroomDirectory();
        directory.Replace("2026/2027", [.. Contexts, Contexts[0], Contexts[0] with { AcademicYear = "2027/2028" }]);
        Assert.Equal(3, directory.Classes.Sum(x => x.Units.Count));
        Assert.All(directory.Classes, x => Assert.Equal("2026/2027", x.AcademicYear));
    }
}
