using Microsoft.EntityFrameworkCore;

namespace Oasis.Repository;

public sealed class EFStore<TTenantId>(DbContext context, TTenantId tenant) : IEntityTables<TTenantId>
where TTenantId : notnull
{
    public const string TenantProperty = "TenantId";

    public IEntityTable<TEntityId, TEntity> Table<TEntityId, TEntity>()
    where TEntityId : notnull
    where TEntity : class, HasId<TEntityId>
    {
        return new EFTable<TTenantId, TEntityId, TEntity>(context, tenant);
    }

    public Task Save(CancellationToken cancellationToken)
    {
        return context.SaveChangesAsync(cancellationToken);
    }
}
