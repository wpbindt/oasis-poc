using Microsoft.EntityFrameworkCore;
using Oasis.Legacy.Api;
using Oasis.Legacy.Infrastructure;
using Oasis.Repository;
using Oasis.Server.Communication;
using Oasis.Server.Communication.Http;
using Oasis.Server.Messaging;
using Oasis.Server.Tenancy;
using Oasis.Todo;
using Oasis.Todo.Handlers;

namespace Oasis.Legacy;

public static class CompositionRoot
{
    public static IServiceCollection AddLegacy(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddProblemDetails();
        services.AddExceptionHandler<InvalidRequestHandler>();
        services.AddExceptionHandler<RequestRejectedHandler>();
        services.AddExceptionHandler<UnknownEntityHandler>();

        services.AddHttpContextAccessor();
        services.AddScoped(provider =>
            CurrentTenantFromHeader.Read(provider.GetRequiredService<IHttpContextAccessor>()));

        services.AddTodo(configuration);
        services.AddIdentityAccess(configuration);

        return services;
    }

    /// <summary>
    /// The extraction switch, and the only place in the application that knows where the
    /// identity service lives. Both branches satisfy IServiceCommunicator&lt;Guid&gt;;
    /// nothing downstream of here can tell which one it got.
    /// </summary>
    static void AddIdentityAccess(this IServiceCollection services, IConfiguration configuration)
    {
        if (OverTheWire.Enabled(configuration))
        {
            services.AddHttpClient<IServiceCommunicator<Guid>, HttpServiceCommunicator<Guid>>(client =>
                client.BaseAddress = new Uri(OverTheWire.IdentityServiceUrl(configuration)));

            return;
        }

        // Delete these two lines, InProcessIdentityService.cs, and the Identity
        // ProjectReference in Legacy.csproj to finish the extraction. Nothing else in
        // this project mentions Oasis.Identity.
        services.AddSingleton<InProcessIdentityService>();
        services.AddSingleton(provider => provider.GetRequiredService<InProcessIdentityService>().Communicator());
    }

    static void AddTodo(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<TodoDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("Todo")));

        services.AddScoped(provider => new UnitOfWork<Guid>(new EFStore<Guid>(
            provider.GetRequiredService<TodoDbContext>(),
            provider.GetRequiredService<CurrentTenant<Guid>>().Tenant)));

        services.AddScoped<IRepository<Guid, TodoList>>(provider =>
            provider.GetRequiredService<UnitOfWork<Guid>>().Repository<Guid, TodoList>());

        services.AddHandler<CreateTodoList, CreateTodoListResponse, CreateTodoListHandler>();
        services.AddHandler<GetTodoList, GetTodoListResponse, GetTodoListHandler>();
    }

    public static async Task RunLegacyMigrations(this IServiceProvider services, IConfiguration configuration)
    {
        using (var scope = services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<TodoDbContext>().Database.MigrateAsync();
        }

        // While the service is hosted here, its schema is this app's responsibility too.
        // That goes with the reference when the service leaves.
        if (!OverTheWire.Enabled(configuration))
        {
            await services.GetRequiredService<InProcessIdentityService>().RunMigrations();
        }
    }
}
