using RunPlcNet.Domain.Entities;

namespace RunPlcNet.Application.Repositories;

public interface IPlcInfoRepository
{
    Task<List<PlcInfo>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<PlcInfo> AddAsync(string ipAddr, int portNo, CancellationToken cancellationToken = default);

    Task DeleteByIdAsync(int id, CancellationToken cancellationToken = default);
}
