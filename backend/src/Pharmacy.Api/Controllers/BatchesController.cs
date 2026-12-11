using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Api.Data;
using Pharmacy.Api.Models;

namespace Pharmacy.Api.Controllers;

public record BatchWriteModel(int ProductId, string BatchNumber, DateOnly ExpiryDate, int Quantity);

[ApiController]
[Route("api/batches")]
[Authorize]
public class BatchesController : ControllerBase
{
    private readonly AppDbContext _db;

    public BatchesController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult> List([FromQuery] int? productId)
    {
        var query = _db.Batches.AsNoTracking().Include(b => b.Product).AsQueryable();

        if (productId.HasValue)
        {
            query = query.Where(b => b.ProductId == productId.Value);
        }

        var batches = await query
            .OrderBy(b => b.ExpiryDate)
            .Select(b => new
            {
                b.Id,
                b.ProductId,
                ProductName = b.Product!.Name,
                b.BatchNumber,
                b.ExpiryDate,
                b.QuantityOnHand,
                b.ReceivedAt,
            })
            .ToListAsync();

        return Ok(batches);
    }

    /// <summary>Books stock in: either a new batch, or adds to an existing one with the same number.</summary>
    [HttpPost]
    public async Task<ActionResult> Create(BatchWriteModel model)
    {
        if (model.Quantity <= 0)
        {
            return BadRequest(new { message = "Quantity must be greater than zero." });
        }

        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == model.ProductId);
        if (product is null)
        {
            return BadRequest(new { message = "Unknown product." });
        }

        var existing = await _db.Batches.FirstOrDefaultAsync(b =>
            b.ProductId == model.ProductId && b.BatchNumber == model.BatchNumber);

        if (existing is not null)
        {
            existing.QuantityOnHand += model.Quantity;
            await _db.SaveChangesAsync();
            return Ok(new { existing.Id, existing.ProductId, existing.BatchNumber, existing.ExpiryDate, existing.QuantityOnHand });
        }

        var batch = new Batch
        {
            ProductId = model.ProductId,
            BatchNumber = model.BatchNumber.Trim(),
            ExpiryDate = model.ExpiryDate,
            QuantityOnHand = model.Quantity,
        };

        _db.Batches.Add(batch);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(List), new { productId = batch.ProductId },
            new { batch.Id, batch.ProductId, batch.BatchNumber, batch.ExpiryDate, batch.QuantityOnHand });
    }
}
