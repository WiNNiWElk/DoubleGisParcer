namespace DoubleGisParser.Models;

public class DoubleGisItem
{
    public string id { get; set; } = string.Empty;
    public string? name { get; set; } = string.Empty;
    public string? address_name { get; set; } = string.Empty;
    public DoubleGisDates dates { get; set; }
}
