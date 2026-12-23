using Microsoft.Extensions.Configuration;

namespace Oasis.Legacy;

/// <summary>
/// The extraction switch. Read through IConfiguration rather than straight off the
/// environment, so `OVER_THE_WIRE=true` still works on the command line while the
/// approval tests can run both settings in one process without racing each other
/// over a process-global variable.
/// </summary>
public static class OverTheWire
{
    public const string Key = "OVER_THE_WIRE";
    public const string IdentityServiceUrlKey = "IDENTITY_SERVICE_URL";

    public static bool Enabled(IConfiguration configuration) => configuration.GetValue<bool>(Key);

    public static string IdentityServiceUrl(IConfiguration configuration) =>
        configuration[IdentityServiceUrlKey]
        ?? throw new InvalidOperationException($"{Key} is on, but no {IdentityServiceUrlKey} was configured.");
}
