using Microsoft.EntityFrameworkCore;
using RunPlcNet.Application.Repositories;
using RunPlcNet.Domain.Entities;
using RunPlcNet.Infrastructure.Data;

namespace RunPlcNet.Infrastructure.Repositories;

public class PlcRunRepository : IPlcRunRepository
{
    private readonly AppDbContext _db;

    public PlcRunRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<List<PlcRun>> GetAllAsync()
    {
        return await _db.PlcRuns
            .AsNoTracking()
            .OrderBy(x => x.Id)
            .ToListAsync();
    }

    public async Task<PlcRun?> GetByIdWithDetailsAsync(int plcRunId)
    {
        var run = await _db.PlcRuns
            .AsNoTracking()
            .Include(x => x.Details)
            .ThenInclude(d => d.PlcAddr!)
            .ThenInclude(a => a.PlcInfo!)
            .FirstOrDefaultAsync(x => x.Id == plcRunId);

        if (run?.Details != null)
        {
            run.Details = run.Details.OrderBy(d => d.SortNo).ToList();
        }

        return run;
    }

    public async Task<PlcRun> AddAsync(string name, CancellationToken cancellationToken = default)
    {
        name = (name ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("组合名称不能为空");
        }

        var entity = new PlcRun
        {
            Name = name
        };

        _db.PlcRuns.Add(entity);
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("该组合名称已存在", ex);
        }

        return entity;
    }

    public async Task UpdateNameAsync(int id, string name, CancellationToken cancellationToken = default)
    {
        name = (name ?? string.Empty).Trim();
        if (id <= 0)
        {
            throw new InvalidOperationException("组合ID不合法");
        }
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new InvalidOperationException("组合名称不能为空");
        }

        var entity = await _db.PlcRuns.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity == null)
        {
            throw new InvalidOperationException("组合不存在");
        }

        entity.Name = name;
        try
        {
            await _db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex)
        {
            throw new InvalidOperationException("该组合名称已存在", ex);
        }
    }

    public async Task DeleteByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0)
        {
            return;
        }

        var entity = await _db.PlcRuns.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity == null)
        {
            return;
        }

        _db.PlcRuns.Remove(entity);
        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task ReplaceDetailsAsync(int plcRunId, IReadOnlyList<PlcRunDetail> details, CancellationToken cancellationToken = default)
    {
        if (plcRunId <= 0)
        {
            throw new InvalidOperationException("组合ID不合法");
        }

        var run = await _db.PlcRuns
            .Include(x => x.Details)
            .FirstOrDefaultAsync(x => x.Id == plcRunId, cancellationToken);

        if (run == null)
        {
            throw new InvalidOperationException("组合不存在");
        }

        if (details == null)
        {
            details = Array.Empty<PlcRunDetail>();
        }

        foreach (var d in run.Details.ToList())
        {
            _db.PlcRunDetails.Remove(d);
        }

        foreach (var d in details.OrderBy(x => x.SortNo))
        {
            if (d.PlcAddrId <= 0)
            {
                throw new InvalidOperationException("明细点位不能为空");
            }

            _db.PlcRunDetails.Add(new PlcRunDetail
            {
                PlcRunId = plcRunId,
                PlcAddrId = d.PlcAddrId,
                SortNo = d.SortNo,
                PlcValue = d.PlcValue,
                TimeOutSecond = d.TimeOutSecond
            });
        }

        await _db.SaveChangesAsync(cancellationToken);
    }
}
