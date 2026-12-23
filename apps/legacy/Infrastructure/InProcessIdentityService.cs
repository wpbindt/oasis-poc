using Oasis.Identity;
using Oasis.Server.Communication;
using Oasis.Server.Communication.InProcess;
using Oasis.Server.Messaging;
using Oasis.Server.Tenancy;

namespace Oasis.Legacy.Infrastructure;

/// <summary>
/// The identity service, hosted inside this process but kept in a container of its own:
/// its own DbContext, its own UnitOfWork, its own dispatcher. Sharing the legacy app's
/// container would let the two services' registrations collide — both want a
/// UnitOfWork&lt;Guid&gt;, and whichever registered last would win — producing failures
/// that could not possibly happen once the service runs somewhere else.
///
/// Keeping the containers apart means the only thing joining the two sides is the
/// communicator, which is precisely the situation after extraction.
/// </summary>
public sealed class InProcessIdentityService(IConfiguration configuration) : IDisposable
{
    readonly ServiceProvider services = new ServiceCollection()
        .AddLogging()
        .AddScoped<CurrentTenant<Guid>>()
        .AddIdentity(configuration)
        .BuildServiceProvider();

    public IServiceCommunicator<Guid> Communicator() =>
        new InProcessServiceCommunicator<Guid>(
            services.GetRequiredService<IServiceScopeFactory>(),
            services.GetRequiredService<RequestDispatcher>());

    public Task RunMigrations() => ((IServiceProvider)services).RunIdentityMigrations();

    public void Dispose() => services.Dispose();
}
