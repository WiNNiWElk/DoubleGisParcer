namespace DoubleGisParser.Models;

public class Organization
{
    public int Id { get; set; }
    public string ExternalId { get; set; } = string.Empty; 
    public string? Name { get; set; } = string.Empty;
    public string? Address { get; set; }
    public string? Phone { get; set; }
    public DateTime CreatedAt { get; set; }
    public string Url { get; set; } = string.Empty;
    public DateTime ParcedAt { get; set; }
}
