namespace SchoolGether.Application.Institutions;

public interface IInstitutionDirectory
{
    Task<bool> ExistsAsync(int institutionId, CancellationToken cancellationToken);
    Task<string?> GetActiveNameAsync(int institutionId, CancellationToken cancellationToken) => Task.FromResult<string?>(null);
    Task<int> CreateAsync(string name, int createdBy, CancellationToken cancellationToken);
}
