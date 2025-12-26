using Microsoft.EntityFrameworkCore;
using RunPlcNet.Application.Repositories;
using RunPlcNet.Domain.Entities;
using RunPlcNet.Infrastructure.Data;

namespace RunPlcNet.Infrastructure.Repositories;

public class PlcInfoRepository : IPlcInfoRepository
{
    private readonly AppDbContext _db;

    public PlcInfoRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<PlcInfo>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _db.PlcInfos
            .AsNoTracking()
            .OrderByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public async Task<PlcInfo> AddAsync(string ipAddr, int portNo, CancellationToken cancellationToken = default)
    {
        ipAddr = (ipAddr ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(ipAddr))
        {
            throw new InvalidOperationException("IP地址不能为空");
        }

        if (portNo <= 0 || portNo > 65535)
        {
            throw new InvalidOperationException("端口号不合法");
        }

        var entity = new PlcInfo
        {
            IpAddr = ipAddr,
            PortNo = portNo
        };

        _db.PlcInfos.Add(entity);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("该PLC已存在", ex);
        }

        return entity;
    }

    public async Task DeleteByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.PlcInfos.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity == null)
        {
            return;
        }

        _db.PlcInfos.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
