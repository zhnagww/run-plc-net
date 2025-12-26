namespace RunPlcNet.Domain.Entities;

public class PlcRunDetail
{
    public int Id { get; set; }

    public int PlcRunId { get; set; }

    public int PlcAddrId { get; set; }

    public int SortNo { get; set; }

    public short PlcValue { get; set; }

    public int TimeOutSecond { get; set; }

    public PlcRun PlcRun { get; set; } = null!;

    public PlcAddr PlcAddr { get; set; } = null!;
}
