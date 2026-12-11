using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Api.Data;
using Pharmacy.Api.Models;

namespace Pharmacy.Api.Controllers;

public record ProductDto(int Id, string Name, string? GenericName, string Form, string? Strength,
    decimal UnitPrice, int ReorderLevel, int StockOnHand, DateOnly? NearestExpiry);

public record ProductWriteModel(string Name, string? GenericName, string Form, string? Strength,
    decimal UnitPrice, int ReorderLevel);

[ApiController]
[Route("api/products")]
[Authorize]
public class ProductsController : ControllerBase
{
    private readonly AppDbContext _db;

    public ProductsController(AppDbContext db) => _db = db;

    [HttpGet]
    public async Task<ActionResult<IEnumerable<ProductDto>>> List([FromQuery] string? search)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var query = _db.Products.AsNoTracking().Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim().ToLower();
            query = query.Where(p => p.Name.ToLower().Contains(term)
                || (p.GenericName != null && p.GenericName.ToLower().Contains(term)));
        }

        var products = await query
            .OrderBy(p => p.Name)
            .Select(p => new ProductDto(
                p.Id, p.Name, p.GenericName, p.Form, p.Strength, p.UnitPrice, p.ReorderLevel,
                p.Batches.Where(b => b.ExpiryDate >= today).Sum(b => b.QuantityOnHand),
                p.Batches.Where(b => b.ExpiryDate >= today).Min(b => (DateOnly?)b.ExpiryDate)))
            .ToListAsync();

        return Ok(products);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<object>> Get(int id)
    {
        var product = await _db.Products.AsNoTracking()
            .Include(p => p.Batches)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (product is null)
        {
            return NotFound();
        }

        return Ok(new
        {
            product.Id,
            product.Name,
            product.GenericName,
            product.Form,
            product.Strength,
            product.UnitPrice,
            product.ReorderLevel,
            batches = product.Batches
                .OrderBy(b => b.ExpiryDate)
                .Select(b => new { b.Id, b.BatchNumber, b.ExpiryDate, b.QuantityOnHand }),
        });
    }

    [HttpPost]
    [Authorize(Roles = Roles.Manager)]
    public async Task<ActionResult<ProductDto>> Create(ProductWriteModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
        {
            return BadRequest(new { message = "Name is required." });
        }

        var product = new Product
        {
            Name = model.Name.Trim(),
            GenericName = model.GenericName,
            Form = model.Form,
            Strength = model.Strength,
            UnitPrice = model.UnitPrice,
            ReorderLevel = model.ReorderLevel,
        };

        _db.Products.Add(product);
        await _db.SaveChangesAsync();

        return CreatedAtAction(nameof(Get), new { id = product.Id },
            new ProductDto(product.Id, product.Name, product.GenericName, product.Form,
                product.Strength, product.UnitPrice, product.ReorderLevel, 0, null));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Manager)]
    public async Task<IActionResult> Update(int id, ProductWriteModel model)
    {
        var product = await _db.Products.FirstOrDefaultAsync(p => p.Id == id);
        if (product is null)
        {
            return NotFound();
        }

        product.Name = model.Name.Trim();
        product.GenericName = model.GenericName;
        product.Form = model.Form;
        product.Strength = model.Strength;
        product.UnitPrice = model.UnitPrice;
        product.ReorderLevel = model.ReorderLevel;

        await _db.SaveChangesAsync();
        return NoContent();
    }
}
