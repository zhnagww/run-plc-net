namespace RunPlcNet.Domain.Entities;

public class PlcAddr
{
    public int Id { get; set; }

    public int PlcInfoId { get; set; }

    public int PlcNo { get; set; }

    public string Name { get; set; } = string.Empty;

    public int Type { get; set; }

    public PlcInfo PlcInfo { get; set; } = null!;
}
