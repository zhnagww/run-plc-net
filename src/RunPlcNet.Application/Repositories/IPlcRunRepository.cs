using RunPlcNet.Domain.Entities;

namespace RunPlcNet.Application.Repositories;

public interface IPlcRunRepository
{
    Task<List<PlcRun>> GetAllAsync();

    Task<PlcRun?> GetByIdWithDetailsAsync(int plcRunId);

    Task<PlcRun> AddAsync(string name, CancellationToken cancellationToken = default);

    Task UpdateNameAsync(int id, string name, CancellationToken cancellationToken = default);

    Task DeleteByIdAsync(int id, CancellationToken cancellationToken = default);

    Task ReplaceDetailsAsync(int plcRunId, IReadOnlyList<PlcRunDetail> details, CancellationToken cancellationToken = default);
}
