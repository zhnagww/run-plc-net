using Microsoft.EntityFrameworkCore;
using RunPlcNet.Application.Repositories;
using RunPlcNet.Domain.Entities;
using RunPlcNet.Infrastructure.Data;

namespace RunPlcNet.Infrastructure.Repositories;

public class PlcAddrRepository : IPlcAddrRepository
{
    private readonly AppDbContext _db;

    public PlcAddrRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<PlcAddr>> GetByPlcInfoIdAsync(int plcInfoId, CancellationToken cancellationToken = default)
    {
        return await _db.PlcAddrs
            .AsNoTracking()
            .Where(x => x.PlcInfoId == plcInfoId)
            .OrderBy(x => x.PlcNo)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<PlcAddr>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _db.PlcAddrs
            .AsNoTracking()
            .Include(x => x.PlcInfo)
            .OrderBy(x => x.PlcInfoId)
            .ThenBy(x => x.PlcNo)
            .ToListAsync(cancellationToken);
    }

    public async Task<PlcAddr> AddAsync(int plcInfoId, int plcNo, string name, int type, CancellationToken cancellationToken = default)
    {
        name = (name ?? string.Empty).Trim();
        if (plcInfoId <= 0)
        {
            throw new InvalidOperationException("PLC不能为空");
        }

        if (plcNo < 0)
        {
            throw new InvalidOperationException("offset 必须 >= 0");
        }

        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("名称不能为空");
        }

        if (type != 1 && type != 2)
        {
            throw new InvalidOperationException("类型不合法");
        }

        var entity = new PlcAddr
        {
            PlcInfoId = plcInfoId,
            PlcNo = plcNo,
            Name = name,
            Type = type
        };

        _db.PlcAddrs.Add(entity);

        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("该点位已存在", ex);
        }

        return entity;
    }

    public async Task DeleteByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.PlcAddrs.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity == null)
        {
            return;
        }

        _db.PlcAddrs.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
