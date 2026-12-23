namespace Oasis.Repository;

public class InMemoryRepositoryTests
    : RepositoryTests<string, TestEntity, TenantScopedTestEntity>
{
    readonly InMemoryDatabase database = new();

    protected override string TenantA => "tenant-a";
    protected override string TenantB => "tenant-b";

    protected override UnitOfWork<string> Open(string tenant)
    {
        return new UnitOfWork<string>(new InMemoryStore<string>(database, tenant));
    }

    protected override TestEntity PlatformEntity(int id)
    {
        return new TestEntity(id);
    }

    protected override TenantScopedTestEntity TenantScopedEntity(int id)
    {
        return new TenantScopedTestEntity(id);
    }
}


public class TestEntity(int id) : HasId<int>
{
    public int Id { get; } = id;
}


public class TenantScopedTestEntity(int id) : HasId<int>, ITenantScoped<string>
{
    public int Id { get; } = id;
}
