namespace Pharmacy.Api.Models;

public class Product
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? GenericName { get; set; }
    /// <summary>Tablet, Syrup, Capsule, Injection ...</summary>
    public string Form { get; set; } = "Tablet";
    public string? Strength { get; set; }
    public decimal UnitPrice { get; set; }
    /// <summary>Stock at or below this level raises a low-stock alert.</summary>
    public int ReorderLevel { get; set; } = 20;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Batch> Batches { get; set; } = new();
}
