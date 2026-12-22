namespace Modern10.WebApi;

public class Port
{
    public int Id { get; set; }

    public string Name { get; set; }

    public string Country { get; set; }
}

public sealed class PortSummary
{
    public PortSummary(int id, string name)
    {
        Id = id;
        Name = name;
    }

    public int Id { get; }

    public string Name { get; }
}
