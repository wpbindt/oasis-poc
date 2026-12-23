using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Oasis.Identity.Contracts;
using Oasis.Identity.Handlers;
using Oasis.Identity.Infrastructure;
using Oasis.Repository;
using Oasis.Server.Messaging;
using Oasis.Server.Tenancy;

namespace Oasis.Identity;

/// <summary>
/// Everything the identity service needs, in one call: its schema, its repositories
/// and its handlers. The legacy app calls this to host the service in its own process;
/// apps/identity-service calls the very same method to host it on its own. That the
/// two hosts share this method is what makes the extraction a move rather than a rewrite.
/// </summary>
public static class IdentityComposition
{
    public static IServiceCollection AddIdentity(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<IdentityDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Identity")));

        services.AddScoped(provider => new UnitOfWork<Guid>(new EFStore<Guid>(
            provider.GetRequiredService<IdentityDbContext>(),
            provider.GetRequiredService<CurrentTenant<Guid>>().Tenant)));

        services.AddScoped<IRepository<Guid, User>>(provider =>
            provider.GetRequiredService<UnitOfWork<Guid>>().Repository<Guid, User>());

        services.AddHandler<CreateUser, CreateUserResponse, CreateUserHandler>();
        services.AddHandler<GetUser, GetUserResponse, GetUserHandler>();

        return services;
    }

    public static async Task RunIdentityMigrations(this IServiceProvider services)
    {
        using var scope = services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IdentityDbContext>().Database.MigrateAsync();
    }
}
