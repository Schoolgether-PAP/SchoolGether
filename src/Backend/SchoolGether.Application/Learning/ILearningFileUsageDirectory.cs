namespace SchoolGether.Application.Learning;
public interface ILearningFileUsageDirectory
{
    Task<long> UsageAsync(int institutionId, CancellationToken ct);
}
