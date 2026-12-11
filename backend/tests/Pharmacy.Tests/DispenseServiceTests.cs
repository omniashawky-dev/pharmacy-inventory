using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Pharmacy.Api.Data;
using Pharmacy.Api.Models;
using Pharmacy.Api.Services;
using Xunit;

namespace Pharmacy.Tests;

public class DispenseServiceTests : IDisposable
{
    private readonly SqliteConnection _connection;
    private readonly AppDbContext _db;
    private readonly DispenseService _service;

    public DispenseServiceTests()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_connection)
            .Options;

        _db = new AppDbContext(options);
        _db.Database.EnsureCreated();
        _service = new DispenseService(_db);
    }

    [Fact]
    public async Task Dispense_uses_the_batch_that_expires_first()
    {
        var product = AddProduct();
        AddBatch(product.Id, "LATE", new DateOnly(2027, 6, 1), 50);
        AddBatch(product.Id, "SOON", new DateOnly(2027, 1, 15), 50);

        var lines = await _service.DispenseAsync(product.Id, 10, "RX-1", "tester");

        Assert.Single(lines);
        Assert.Equal("SOON", lines[0].BatchNumber);
        Assert.Equal(10, lines[0].Quantity);
    }

    [Fact]
    public async Task Dispense_ignores_expired_batches()
    {
        var product = AddProduct();
        AddBatch(product.Id, "EXPIRED", new DateOnly(2025, 1, 1), 100);
        AddBatch(product.Id, "VALID", new DateOnly(2027, 3, 1), 30);

        var lines = await _service.DispenseAsync(product.Id, 20, null, "tester");

        Assert.Single(lines);
        Assert.Equal("VALID", lines[0].BatchNumber);

        var expired = await _db.Batches.SingleAsync(b => b.BatchNumber == "EXPIRED");
        Assert.Equal(100, expired.QuantityOnHand);
    }

    [Fact]
    public async Task Dispense_splits_across_batches_when_one_is_not_enough()
    {
        var product = AddProduct();
        AddBatch(product.Id, "FIRST", new DateOnly(2027, 2, 1), 15);
        AddBatch(product.Id, "SECOND", new DateOnly(2027, 8, 1), 40);

        var lines = await _service.DispenseAsync(product.Id, 25, null, "tester");

        Assert.Equal(2, lines.Count);
        Assert.Equal(("FIRST", 15), (lines[0].BatchNumber, lines[0].Quantity));
        Assert.Equal(("SECOND", 10), (lines[1].BatchNumber, lines[1].Quantity));

        var first = await _db.Batches.SingleAsync(b => b.BatchNumber == "FIRST");
        Assert.Equal(0, first.QuantityOnHand);
    }

    [Fact]
    public async Task Dispense_throws_when_stock_is_insufficient()
    {
        var product = AddProduct();
        AddBatch(product.Id, "ONLY", new DateOnly(2027, 5, 1), 5);

        var ex = await Assert.ThrowsAsync<InsufficientStockException>(
            () => _service.DispenseAsync(product.Id, 12, null, "tester"));

        Assert.Equal(5, ex.Available);
        Assert.Empty(_db.DispenseRecords);
    }

    [Fact]
    public async Task Dispense_rejects_non_positive_quantity()
    {
        var product = AddProduct();

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => _service.DispenseAsync(product.Id, 0, null, "tester"));
    }

    private Product AddProduct()
    {
        var product = new Product { Name = "Test product", Form = "Tablet", UnitPrice = 10m };
        _db.Products.Add(product);
        _db.SaveChanges();
        return product;
    }

    private void AddBatch(int productId, string number, DateOnly expiry, int quantity)
    {
        _db.Batches.Add(new Batch
        {
            ProductId = productId,
            BatchNumber = number,
            ExpiryDate = expiry,
            QuantityOnHand = quantity,
        });
        _db.SaveChanges();
    }

    public void Dispose()
    {
        _db.Dispose();
        _connection.Dispose();
    }
}
