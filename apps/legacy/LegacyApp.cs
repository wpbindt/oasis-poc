using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Oasis.Legacy.Api;

namespace Oasis.Legacy.App;

public sealed class LegacyApp
{
    WebApplication? app;

    public async Task Initialize(string[] args, Action<IConfigurationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder.Configuration);

        builder.Services.AddLegacy(builder.Configuration);

        app = builder.Build();

        await app.Services.RunLegacyMigrations(app.Configuration);

        app.UseExceptionHandler();
        app.MapLegacyApi();
    }

    public void Serve()
    {
        if (app is null) throw new InvalidOperationException("Initialize first.");

        app.Run();
    }

    /// <summary>
    /// Starts serving without blocking and reports the address it bound to, so a test
    /// can run the real application on an ephemeral port. Same app, same composition
    /// root, same Kestrel as `Serve`.
    /// </summary>
    public async Task<string> Start()
    {
        if (app is null) throw new InvalidOperationException("Initialize first.");

        await app.StartAsync();

        return app.Services.GetRequiredService<IServer>().Features
            .Get<IServerAddressesFeature>()!.Addresses.First();
    }

    public Task Stop() => app?.StopAsync() ?? Task.CompletedTask;

    public ValueTask DisposeAsync() => app?.DisposeAsync() ?? ValueTask.CompletedTask;
}
