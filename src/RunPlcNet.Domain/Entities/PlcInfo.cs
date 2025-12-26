namespace RunPlcNet.Domain.Entities;

public class PlcInfo
{
    public int Id { get; set; }

    public string IpAddr { get; set; } = string.Empty;

    public int PortNo { get; set; } = 502;

    public ICollection<PlcAddr> PlcAddrs { get; set; } = new List<PlcAddr>();
}
