namespace RunPlcNet.Domain.Entities;

public class PlcRun
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ICollection<PlcRunDetail> Details { get; set; } = new List<PlcRunDetail>();
}
