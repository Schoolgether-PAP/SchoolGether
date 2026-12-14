using System.Linq.Expressions;
using SchoolGether.Application.Academic;
namespace SchoolGether.Infrastructure.Academic;

// Authorization stays in Academic; consumer modules only apply its authenticated projection.
internal static class AuthorizedContextQuery
{
    public static Expression<Func<T, bool>> Match<T>(IEnumerable<LearningContext> contexts)
    {
        var row = Expression.Parameter(typeof(T), "row");
        Expression filter = Expression.Constant(false);
        foreach (var c in contexts)
        {
            Expression term = Expression.Equal(Expression.Property(row, "CourseId"), Expression.Constant(c.CourseId));
            term = Expression.AndAlso(term, Expression.Equal(Expression.Property(row, "ClassId"), Expression.Constant(c.ClassId)));
            term = Expression.AndAlso(term, Expression.Equal(Expression.Property(row, "UnitId"), Expression.Constant(c.UnitId)));
            term = Expression.AndAlso(term, Expression.Equal(Expression.Property(row, "AcademicYear"), Expression.Constant(c.AcademicYear)));
            filter = Expression.OrElse(filter, term);
        }
        return Expression.Lambda<Func<T, bool>>(filter, row);
    }
    public static Expression<Func<T, bool>> Search<T>(IEnumerable<LearningContext> contexts, string search, Expression<Func<T, bool>> text)
    {
        var matches = Match<T>(contexts.Where(c => c.ClassName.Contains(search, StringComparison.OrdinalIgnoreCase) || c.UnitName.Contains(search, StringComparison.OrdinalIgnoreCase)));
        var body = new ReplaceParameter(matches.Parameters[0], text.Parameters[0]).Visit(matches.Body)!;
        return Expression.Lambda<Func<T, bool>>(Expression.OrElse(text.Body, body), text.Parameters);
    }
    sealed class ReplaceParameter(ParameterExpression from, ParameterExpression to) : ExpressionVisitor
    { protected override Expression VisitParameter(ParameterExpression node) => node == from ? to : node; }
}
