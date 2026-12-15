namespace LendCore.Legacy.Data;

public sealed record LegacyCustomer(string Code, string Name, string Facility, decimal Limit, decimal Available);

/// <summary>Deliberately in-memory and customer-specific, representing the old desktop data access style.</summary>
public sealed class LegacyCustomerRepository
{
    private static readonly LegacyCustomer[] Customers =
    [
        new("BANK_A", "Bank A", "FAC-UK-001", 10_000_000m, 8_500_000m),
        new("BANK_B", "Bank B", "FAC-UK-002", 12_000_000m, 9_000_000m)
    ];

    public IReadOnlyList<LegacyCustomer> GetCustomers() => Customers;
}
