using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Oasis.Identity;
using Oasis.Identity.Contracts;

using Oasis.Server.Communication.Http;

namespace Oasis.IdentityService.App;

/// <summary>
/// The identity service on its own two feet. Its handlers and schema come from the very
/// same AddIdentity call the legacy app uses to host it in process — the only thing this
/// project adds is a way in from the network.
/// </summary>
public sealed class IdentityServiceApp
{
    WebApplication? app;

    public async Task Initialize(string[] args, Action<IConfigurationBuilder>? configure = null)
    {
        var builder = WebApplication.CreateBuilder(args);
        configure?.Invoke(builder.Configuration);

        builder.Services.AddProblemDetails();
        builder.Services.AddExceptionHandler<InvalidRequestHandler>();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped(provider =>
            CurrentTenantFromHeader.Read(provider.GetRequiredService<IHttpContextAccessor>()));

        builder.Services.AddIdentity(builder.Configuration);

        app = builder.Build();

        await app.Services.RunIdentityMigrations();

        app.UseExceptionHandler();

        // The routes are the request type names, which is the same convention
        // HttpServiceCommunicator posts to. Neither side spells out a URL.
        app.MapCommand<Guid, CreateUser, CreateUserResponse>();
        app.MapCommand<Guid, GetUser, GetUserResponse>();
    }

    public void Serve()
    {
        if (app is null) throw new InvalidOperationException("Initialize first.");

        app.Run();
    }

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
