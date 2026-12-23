using Microsoft.AspNetCore.Http;
using Oasis.Server.Tenancy;

namespace Oasis.Server.Communication.Http;

/// <summary>
/// The server-side counterpart of the tenant header HttpServiceCommunicator sends. Any
/// host that serves requests reads the current tenant this way, so a service keeps
/// resolving tenants the same way after it is extracted.
/// </summary>
public static class CurrentTenantFromHeader
{
    public static CurrentTenant<Guid> Read(IHttpContextAccessor context)
    {
        return new CurrentTenant<Guid>
        {
            Tenant = Guid.TryParse(context.HttpContext?.Request.Headers[TenantHeader.Name], out var id)
                ? id
                : Guid.Empty,
        };
    }
}
