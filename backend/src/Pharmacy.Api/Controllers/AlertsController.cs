using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Api.Data;

namespace Pharmacy.Api.Controllers;

[ApiController]
[Route("api/alerts")]
[Authorize]
public class AlertsController : ControllerBase
{
    private readonly AppDbContext _db;

    public AlertsController(AppDbContext db) => _db = db;

    /// <summary>Low stock (at or below reorder level) and batches expiring within 60 days.</summary>
    [HttpGet]
    public async Task<ActionResult> Get()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var horizon = today.AddDays(60);

        var lowStock = await _db.Products.AsNoTracking()
            .Where(p => p.IsActive)
            .Select(p => new
            {
                p.Id,
                p.Name,
                p.ReorderLevel,
                StockOnHand = p.Batches.Where(b => b.ExpiryDate >= today).Sum(b => b.QuantityOnHand),
            })
            .Where(p => p.StockOnHand <= p.ReorderLevel)
            .OrderBy(p => p.StockOnHand)
            .ToListAsync();

        var expiringSoon = await _db.Batches.AsNoTracking()
            .Include(b => b.Product)
            .Where(b => b.QuantityOnHand > 0 && b.ExpiryDate >= today && b.ExpiryDate <= horizon)
            .OrderBy(b => b.ExpiryDate)
            .Select(b => new
            {
                b.Id,
                b.ProductId,
                ProductName = b.Product!.Name,
                b.BatchNumber,
                b.ExpiryDate,
                b.QuantityOnHand,
                DaysLeft = b.ExpiryDate.DayNumber - today.DayNumber,
            })
            .ToListAsync();

        return Ok(new { lowStock, expiringSoon });
    }
}
