using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Pharmacy.Api.Data;
using Pharmacy.Api.Services;

namespace Pharmacy.Api.Controllers;

public record DispenseRequest(int ProductId, int Quantity, string? Reference);

[ApiController]
[Route("api/dispense")]
[Authorize]
public class DispenseController : ControllerBase
{
    private readonly DispenseService _dispense;
    private readonly AppDbContext _db;

    public DispenseController(DispenseService dispense, AppDbContext db)
    {
        _dispense = dispense;
        _db = db;
    }

    [HttpPost]
    public async Task<ActionResult> Dispense(DispenseRequest request)
    {
        if (!await _db.Products.AnyAsync(p => p.Id == request.ProductId))
        {
            return BadRequest(new { message = "Unknown product." });
        }

        try
        {
            var lines = await _dispense.DispenseAsync(
                request.ProductId,
                request.Quantity,
                request.Reference,
                User.Identity?.Name ?? "unknown");

            return Ok(new
            {
                productId = request.ProductId,
                quantity = request.Quantity,
                lines = lines.Select(l => new { l.BatchNumber, l.ExpiryDate, l.Quantity }),
            });
        }
        catch (InsufficientStockException ex)
        {
            return Conflict(new { message = ex.Message, available = ex.Available });
        }
        catch (ArgumentOutOfRangeException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
