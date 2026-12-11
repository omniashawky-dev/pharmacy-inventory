using Microsoft.EntityFrameworkCore;
using Pharmacy.Api.Data;
using Pharmacy.Api.Models;

namespace Pharmacy.Api.Services;

public record DispenseLine(string BatchNumber, DateOnly ExpiryDate, int Quantity);

public class InsufficientStockException : Exception
{
    public int Available { get; }

    public InsufficientStockException(int available)
        : base($"Not enough stock: {available} unit(s) available.") => Available = available;
}

public class DispenseService
{
    private readonly AppDbContext _db;

    public DispenseService(AppDbContext db) => _db = db;

    /// <summary>
    /// Dispenses <paramref name="quantity"/> units using first-expiry-first-out: the batch
    /// that expires soonest is used first, and expired batches are ignored.
    /// </summary>
    public async Task<IReadOnlyList<DispenseLine>> DispenseAsync(
        int productId, int quantity, string? reference, string dispensedBy, DateTime? asOf = null)
    {
        if (quantity <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity must be greater than zero.");
        }

        var now = asOf ?? DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);

        var batches = await _db.Batches
            .Where(b => b.ProductId == productId && b.QuantityOnHand > 0 && b.ExpiryDate >= today)
            .OrderBy(b => b.ExpiryDate)
            .ThenBy(b => b.Id)
            .ToListAsync();

        var available = batches.Sum(b => b.QuantityOnHand);
        if (available < quantity)
        {
            throw new InsufficientStockException(available);
        }

        var lines = new List<DispenseLine>();
        var remaining = quantity;

        foreach (var batch in batches)
        {
            if (remaining == 0)
            {
                break;
            }

            var take = Math.Min(batch.QuantityOnHand, remaining);
            batch.QuantityOnHand -= take;
            remaining -= take;

            _db.DispenseRecords.Add(new DispenseRecord
            {
                ProductId = productId,
                BatchId = batch.Id,
                Quantity = take,
                Reference = reference,
                DispensedBy = dispensedBy,
                DispensedAt = now,
            });

            lines.Add(new DispenseLine(batch.BatchNumber, batch.ExpiryDate, take));
        }

        await _db.SaveChangesAsync();
        return lines;
    }
}
