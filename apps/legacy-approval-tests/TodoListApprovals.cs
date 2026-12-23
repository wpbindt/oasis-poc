using System.Runtime.CompilerServices;
using Oasis.Legacy.ApprovalTests.Support;
using Xunit;

namespace Oasis.Legacy.ApprovalTests;

/// <summary>
/// What the legacy application does, recorded end to end over HTTP.
///
/// Every scenario here runs twice — once with the identity service inside the legacy
/// process, once with it extracted behind its own listener — and both runs are approved
/// against the same file. That the one file satisfies both is the claim this POC exists
/// to make: extracting the service changed where it runs, and nothing else.
/// </summary>
public abstract class TodoListApprovals
{
    protected abstract bool OverTheWire { get; }

    [Fact]
    public Task CreatingAndReadingATodoList() => Approve(async conversation =>
    {
        var user = await conversation.Post("/create-user", new { name = "Bob" });

        var list = await conversation.Post("/create-todo-list", new
        {
            userId = user!["id"]!.GetValue<string>(),
            tasks = new[] { "buy beans", "grind beans" },
        });

        await conversation.Get($"/get-todo-list/{list!["id"]!.GetValue<string>()}");
    });

    [Fact]
    public Task ReadingAUserBack() => Approve(async conversation =>
    {
        var user = await conversation.Post("/create-user", new { name = "Bob" });

        await conversation.Get($"/get-user/{user!["id"]!.GetValue<string>()}");
    });

    [Fact]
    public Task CreatingATodoListForAnUnknownUser() => Approve(async conversation =>
        await conversation.Post("/create-todo-list", new
        {
            userId = "11111111-1111-1111-1111-111111111111",
            tasks = new[] { "buy beans" },
        }));

    [Fact]
    public Task AskingForAUserThatDoesNotExist() => Approve(async conversation =>
        await conversation.Get("/get-user/11111111-1111-1111-1111-111111111111"));

    [Fact]
    public Task CreatingAUserWithoutAName() => Approve(async conversation =>
        await conversation.Post("/create-user", new { name = "   " }));

    [Fact]
    public Task CreatingATodoListWithNoTasks() => Approve(async conversation =>
    {
        var user = await conversation.Post("/create-user", new { name = "Bob" });

        await conversation.Post("/create-todo-list", new
        {
            userId = user!["id"]!.GetValue<string>(),
            tasks = Array.Empty<string>(),
        });
    });

    [Fact]
    public Task AskingForATodoListThatDoesNotExist() => Approve(async conversation =>
        await conversation.Get("/get-todo-list/11111111-1111-1111-1111-111111111111"));

    /// <summary>
    /// The tenant travels across the seam as well, so this fails if the header is
    /// dropped on the way to an extracted service.
    /// </summary>
    [Fact]
    public Task OneTenantCannotReadAnothersTodoList() => Approve(async conversation =>
    {
        var user = await conversation.Post("/create-user", new { name = "Bob" });
        var list = await conversation.Post("/create-todo-list", new
        {
            userId = user!["id"]!.GetValue<string>(),
            tasks = new[] { "buy beans" },
        });

        await conversation.AsAnotherTenant().Get($"/get-todo-list/{list!["id"]!.GetValue<string>()}");
    });

    [Fact]
    public Task OneTenantCannotReadAnothersUser() => Approve(async conversation =>
    {
        var user = await conversation.Post("/create-user", new { name = "Bob" });

        await conversation.AsAnotherTenant().Get($"/get-user/{user!["id"]!.GetValue<string>()}");
    });

    async Task Approve(Func<Conversation, Task> scenario, [CallerMemberName] string name = "")
    {
        await using var app = await RunningLegacyApp.Start(OverTheWire);

        // A tenant of its own is all the isolation a scenario needs; the store is
        // partitioned by tenant, so nothing has to be torn down between runs.
        var conversation = new Conversation(app.Client, Guid.NewGuid());
        await scenario(conversation);

        // Named after the scenario, never after the concrete class: both modes approve
        // against the one file, so neither can quietly bless its own behaviour. That is
        // the single thing these tests exist to prevent.
        await Approver.Approve(conversation.Exchanges, name);
    }
}

public sealed class InProcessTodoListApprovals : TodoListApprovals
{
    protected override bool OverTheWire => false;
}

public sealed class OverTheWireTodoListApprovals : TodoListApprovals
{
    protected override bool OverTheWire => true;
}
