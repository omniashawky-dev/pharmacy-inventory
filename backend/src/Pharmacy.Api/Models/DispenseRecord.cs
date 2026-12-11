namespace Pharmacy.Api.Models;

public class DispenseRecord
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public int BatchId { get; set; }
    public Batch? Batch { get; set; }
    public int Quantity { get; set; }
    public string? Reference { get; set; }
    public string DispensedBy { get; set; } = string.Empty;
    public DateTime DispensedAt { get; set; } = DateTime.UtcNow;
}
