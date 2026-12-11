using Microsoft.AspNetCore.Identity;
using Pharmacy.Api.Models;

namespace Pharmacy.Api.Data;

public static class SeedData
{
    /// <summary>
    /// Seeds two demo users and a handful of products/batches so the API is usable
    /// straight after <c>dotnet run</c>. Demo credentials only - never use this pattern in production.
    /// </summary>
    public static void EnsureSeeded(AppDbContext db)
    {
        if (db.Users.Any())
        {
            return;
        }

        var hasher = new PasswordHasher<User>();

        var pharmacist = new User { Username = "pharmacist", FullName = "Demo Pharmacist", Role = Roles.Pharmacist };
        pharmacist.PasswordHash = hasher.HashPassword(pharmacist, "pharmacist123");

        var manager = new User { Username = "manager", FullName = "Demo Manager", Role = Roles.Manager };
        manager.PasswordHash = hasher.HashPassword(manager, "manager123");

        db.Users.AddRange(pharmacist, manager);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var paracetamol = new Product
        {
            Name = "Panadol 500 mg",
            GenericName = "Paracetamol",
            Form = "Tablet",
            Strength = "500 mg",
            UnitPrice = 25m,
            ReorderLevel = 50,
        };
        var amoxicillin = new Product
        {
            Name = "Amoxil 500 mg",
            GenericName = "Amoxicillin",
            Form = "Capsule",
            Strength = "500 mg",
            UnitPrice = 60m,
            ReorderLevel = 30,
        };
        var vitaminD = new Product
        {
            Name = "Vitamin D3 Drops",
            GenericName = "Cholecalciferol",
            Form = "Drops",
            Strength = "1000 IU/ml",
            UnitPrice = 95m,
            ReorderLevel = 15,
        };

        db.Products.AddRange(paracetamol, amoxicillin, vitaminD);
        db.SaveChanges();

        db.Batches.AddRange(
            new Batch { ProductId = paracetamol.Id, BatchNumber = "PND-2401", ExpiryDate = today.AddMonths(6), QuantityOnHand = 120 },
            new Batch { ProductId = paracetamol.Id, BatchNumber = "PND-2312", ExpiryDate = today.AddMonths(2), QuantityOnHand = 40 },
            new Batch { ProductId = amoxicillin.Id, BatchNumber = "AMX-2402", ExpiryDate = today.AddMonths(9), QuantityOnHand = 25 },
            new Batch { ProductId = vitaminD.Id, BatchNumber = "VTD-2405", ExpiryDate = today.AddMonths(1), QuantityOnHand = 12 });

        db.SaveChanges();
    }
}
