using Oasis.Repository;

namespace Oasis.Identity;

public sealed class User : HasId<Guid>, ITenantScoped<Guid>
{
    public User(Guid id, string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("A user must have a name.", nameof(name));
        }

        Id = id;
        Name = name;
    }

    public Guid Id { get; }

    public string Name { get; private set; }
}
