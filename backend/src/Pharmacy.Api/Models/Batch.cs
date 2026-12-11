namespace Pharmacy.Api.Models;

public class Batch
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product? Product { get; set; }
    public string BatchNumber { get; set; } = string.Empty;
    public DateOnly ExpiryDate { get; set; }
    public int QuantityOnHand { get; set; }
    public DateTime ReceivedAt { get; set; } = DateTime.UtcNow;
}
