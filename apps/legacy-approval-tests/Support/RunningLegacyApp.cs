using Microsoft.Extensions.Configuration;
using Oasis.IdentityService.App;
using Oasis.Legacy;
using Oasis.Legacy.App;

namespace Oasis.Legacy.ApprovalTests.Support;

/// <summary>
/// The legacy application, actually running: real composition root, real Kestrel, real
/// HTTP in and out. The only thing a test chooses is where the identity service lives —
/// inside this process, or behind its own listener on a loopback port.
/// </summary>
public sealed class RunningLegacyApp : IAsyncDisposable
{
    const string TodoConnectionString =
        "Server=localhost,1434;Database=OasisTodo;User Id=sa;Password=Oasis1234!;TrustServerCertificate=True";
    const string IdentityConnectionString =
        "Server=localhost,1434;Database=OasisIdentity;User Id=sa;Password=Oasis1234!;TrustServerCertificate=True";

    // Port 0 lets the OS pick, so the two modes can run side by side and nothing in the
    // suite depends on a port being free.
    const string Ephemeral = "http://127.0.0.1:0";

    readonly LegacyApp legacy;
    readonly IdentityServiceApp? identityService;

    RunningLegacyApp(LegacyApp legacy, IdentityServiceApp? identityService, HttpClient client)
    {
        this.legacy = legacy;
        this.identityService = identityService;
        Client = client;
    }

    public HttpClient Client { get; }

    public static async Task<RunningLegacyApp> Start(bool overTheWire)
    {
        IdentityServiceApp? identityService = null;
        var settings = new Dictionary<string, string?>
        {
            ["ConnectionStrings:Todo"] = TodoConnectionString,
            ["ConnectionStrings:Identity"] = IdentityConnectionString,
            [OverTheWire.Key] = overTheWire.ToString(),

            // The applications' own logs would bury the one line that matters when a
            // scenario fails.
            ["Logging:LogLevel:Default"] = "Warning",
        };

        if (overTheWire)
        {
            identityService = new IdentityServiceApp();
            await identityService.Initialize([], Configure(settings, Ephemeral));
            settings[OverTheWire.IdentityServiceUrlKey] = await identityService.Start();
        }

        var legacy = new LegacyApp();
        await legacy.Initialize([], Configure(settings, Ephemeral));
        var address = await legacy.Start();

        return new RunningLegacyApp(legacy, identityService, new HttpClient { BaseAddress = new Uri(address) });
    }

    // Configuration rather than the process environment, so both modes can run in one
    // test assembly without one setting a variable out from under the other.
    static Action<IConfigurationBuilder> Configure(Dictionary<string, string?> settings, string urls) =>
        configuration => configuration.AddInMemoryCollection(
            new Dictionary<string, string?>(settings) { ["urls"] = urls });

    public async ValueTask DisposeAsync()
    {
        Client.Dispose();

        await legacy.Stop();
        await legacy.DisposeAsync();

        if (identityService is not null)
        {
            await identityService.Stop();
            await identityService.DisposeAsync();
        }
    }
}
