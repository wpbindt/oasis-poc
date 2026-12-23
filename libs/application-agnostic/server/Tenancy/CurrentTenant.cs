namespace Oasis.Server.Tenancy;

public sealed class CurrentTenant<TTenant> where TTenant : notnull
{
    public TTenant Tenant { get; set; } = default!;
}
