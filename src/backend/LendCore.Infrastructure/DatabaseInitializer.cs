using Microsoft.EntityFrameworkCore;

namespace LendCore.Infrastructure;

public static class DatabaseInitializer
{
    public static readonly Guid BankAFacilityId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    public static readonly Guid BankBFacilityId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    public static readonly Guid BankCFacilityId = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");

    public static async Task InitializeAsync(LendCoreDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);
        var facilities = new[]
        {
            new FacilityEntity
            {
                Id = BankAFacilityId,
                TenantCode = "BANK_A",
                Name = "FAC-UK-001",
                Currency = "GBP",
                Limit = 10_000_000m,
                Available = 8_500_000m
            },
            new FacilityEntity
            {
                Id = BankBFacilityId,
                TenantCode = "BANK_B",
                Name = "FAC-UK-002",
                Currency = "GBP",
                Limit = 12_000_000m,
                Available = 9_000_000m
            },
            new FacilityEntity
            {
                Id = BankCFacilityId,
                TenantCode = "BANK_C",
                Name = "FAC-EMEA-003",
                Currency = "GBP",
                Limit = 15_000_000m,
                Available = 11_500_000m
            }
        };

        var existingIds = await db.Facilities
            .Select(facility => facility.Id)
            .ToHashSetAsync(cancellationToken);
        db.Facilities.AddRange(facilities.Where(facility => !existingIds.Contains(facility.Id)));

        await db.SaveChangesAsync(cancellationToken);
    }
}

