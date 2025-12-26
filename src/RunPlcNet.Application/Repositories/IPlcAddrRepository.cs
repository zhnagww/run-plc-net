using RunPlcNet.Domain.Entities;

namespace RunPlcNet.Application.Repositories;

public interface IPlcAddrRepository
{
    Task<List<PlcAddr>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<List<PlcAddr>> GetByPlcInfoIdAsync(int plcInfoId, CancellationToken cancellationToken = default);

    Task<PlcAddr> AddAsync(int plcInfoId, int plcNo, string name, int type, CancellationToken cancellationToken = default);

    Task DeleteByIdAsync(int id, CancellationToken cancellationToken = default);
}
