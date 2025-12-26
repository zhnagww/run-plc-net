using RunPlcNet.Application.Modbus;
using RunPlcNet.Application.Repositories;

namespace RunPlcNet.Application.Run;

public class PlcRunExecutor
{
    private readonly IPlcRunRepository _plcRunRepository;
    private readonly IModbusService _modbusService;

    public PlcRunExecutor(IPlcRunRepository plcRunRepository, IModbusService modbusService)
    {
        _plcRunRepository = plcRunRepository;
        _modbusService = modbusService;
    }

    public async Task ExecuteAsync(int plcRunId, int loopCount, IProgress<string> log, CancellationToken cancellationToken)
    {
        if (loopCount <= 0)
        {
            throw new InvalidOperationException("循环次数必须 >= 1");
        }

        var run = await _plcRunRepository.GetByIdWithDetailsAsync(plcRunId);
        if (run == null)
        {
            throw new InvalidOperationException("组合不存在");
        }

        if (run.Details == null || run.Details.Count == 0)
        {
            throw new InvalidOperationException("组合明细为空");
        }

        log.Report($"开始执行：{run.Name}，循环 {loopCount} 次");

        await ClearWritePointsAsync(run.Details, log, cancellationToken);

        for (var loop = 1; loop <= loopCount; loop++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            log.Report($"===== 循环 {loop}/{loopCount} =====");

            foreach (var detail in run.Details.OrderBy(d => d.SortNo))
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (detail.PlcAddr == null || detail.PlcAddr.PlcInfo == null)
                {
                    var plcInfoId = detail.PlcAddr?.PlcInfoId;
                    throw new InvalidOperationException($"明细异常：detailId={detail.Id} sortNo={detail.SortNo} plcAddrId={detail.PlcAddrId} plcInfoId={(plcInfoId == null ? "null" : plcInfoId.Value.ToString())}，点位或PLC信息为空");
                }

                var plc = detail.PlcAddr.PlcInfo;
                var offset = detail.PlcAddr.PlcNo;
                var type = detail.PlcAddr.Type;
                var expectOrWrite = (short)detail.PlcValue;
                var timeoutSec = detail.TimeOutSecond <= 0 ? 1 : detail.TimeOutSecond;

                if (type == 1)
                {
                    log.Report($"[{detail.SortNo}] 写 offset={offset} <= {expectOrWrite} ({plc.IpAddr}:{plc.PortNo})");
                    await _modbusService.WriteSingleRegisterShortAsync(plc.IpAddr, plc.PortNo, offset, expectOrWrite, cancellationToken: cancellationToken);
                }
                else if (type == 2)
                {
                    log.Report($"[{detail.SortNo}] 读校验 offset={offset} == {expectOrWrite} 超时={timeoutSec}s ({plc.IpAddr}:{plc.PortNo})");
                    await WaitUntilEqualsAsync(plc.IpAddr, plc.PortNo, offset, expectOrWrite, timeoutSec, log, cancellationToken);
                }
                else
                {
                    throw new InvalidOperationException($"不支持的点位类型 type={type}（仅支持1=写入,2=读取）");
                }
            }
        }

        log.Report("执行完成");
    }

    private async Task ClearWritePointsAsync(IEnumerable<Domain.Entities.PlcRunDetail> details, IProgress<string> log, CancellationToken cancellationToken)
    {
        var writePoints = details
            .Where(d => d.PlcAddr != null && d.PlcAddr.PlcInfo != null && d.PlcAddr.Type == 1)
            .Select(d => new
            {
                Ip = d.PlcAddr!.PlcInfo!.IpAddr,
                Port = d.PlcAddr!.PlcInfo!.PortNo,
                Offset = d.PlcAddr!.PlcNo
            })
            .Distinct()
            .ToList();

        if (writePoints.Count == 0)
        {
            return;
        }

        log.Report($"开始清0写点位：{writePoints.Count} 个");
        foreach (var p in writePoints)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await _modbusService.WriteSingleRegisterShortAsync(p.Ip, p.Port, p.Offset, 0, cancellationToken: cancellationToken);
        }
        log.Report("清0完成");
    }

    private async Task WaitUntilEqualsAsync(string ipAddr, int portNo, int offset, short expected, int timeoutSec, IProgress<string> log, CancellationToken cancellationToken)
    {
        var start = DateTime.UtcNow;

        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var v = await _modbusService.ReadHoldingRegisterShortAsync(ipAddr, portNo, offset, cancellationToken: cancellationToken);
            if (v == expected)
            {
                log.Report($"校验通过 offset={offset} => {v}");
                return;
            }

            var elapsed = DateTime.UtcNow - start;
            if (elapsed.TotalSeconds >= timeoutSec)
            {
                throw new TimeoutException($"校验超时 offset={offset} 当前={v} 期望={expected} 超时={timeoutSec}s");
            }

            await Task.Delay(250, cancellationToken);
        }
    }
}
