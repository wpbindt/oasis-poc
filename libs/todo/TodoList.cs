using Oasis.Repository;

namespace Oasis.Todo;

public sealed class TodoList : HasId<Guid>, ITenantScoped<Guid>
{
    public TodoList(Guid id, Guid userId, IReadOnlyList<string> tasks)
    {
        if (tasks.Count == 0)
        {
            throw new ArgumentException("A todo list must have at least one task.", nameof(tasks));
        }

        if (tasks.Any(string.IsNullOrWhiteSpace))
        {
            throw new ArgumentException("A task must say something.", nameof(tasks));
        }

        Id = id;
        UserId = userId;
        Tasks = tasks.ToList();
    }

    public Guid Id { get; }

    // The owner is held by id, never as a User object. That is what lets the user live
    // in another process without this aggregate noticing.
    public Guid UserId { get; private set; }

    public IReadOnlyList<string> Tasks { get; private set; }
}
