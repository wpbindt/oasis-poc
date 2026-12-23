using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Oasis.Server.Communication.Http;

namespace Oasis.Legacy.ApprovalTests.Support;

/// <summary>
/// Everything a scenario said to the legacy app and everything it heard back, in order.
/// Approving the whole exchange rather than one final answer is what makes a regression
/// in a status code, an error body or an intermediate step fail the test, instead of
/// only a difference in the last response.
/// </summary>
public sealed class Conversation(HttpClient client, Guid tenant)
{
    readonly List<Exchange> exchanges = [];

    public IReadOnlyList<Exchange> Exchanges => exchanges;

    /// <summary>
    /// Carries on the same recorded exchange as somebody else entirely.
    /// </summary>
    public Conversation AsAnotherTenant() => new(client, Guid.NewGuid()) { shared = exchanges };

    List<Exchange>? shared;

    List<Exchange> Log => shared ?? exchanges;

    public Task<JsonNode?> Post(string route, object body) =>
        Record(HttpMethod.Post, route, JsonContent.Create(body, body.GetType()));

    public Task<JsonNode?> Get(string route) => Record(HttpMethod.Get, route, content: null);

    async Task<JsonNode?> Record(HttpMethod method, string route, HttpContent? content)
    {
        using var request = new HttpRequestMessage(method, route) { Content = content };
        request.Headers.Add(TenantHeader.Name, tenant.ToString());

        using var response = await client.SendAsync(request);
        var body = Readable(await response.Content.ReadAsStringAsync());

        Log.Add(new Exchange($"{method} {route}", (int)response.StatusCode, body));

        return body;
    }

    static JsonNode? Readable(string body)
    {
        if (string.IsNullOrWhiteSpace(body)) return null;

        JsonNode? parsed;
        try
        {
            parsed = JsonNode.Parse(body);
        }
        catch (JsonException)
        {
            return JsonValue.Create(body);
        }

        // ProblemDetails carries a fresh trace id on every response. It identifies the
        // request, not the behaviour, and keeping it would make every approval fail for
        // a reason that has nothing to do with where the service is running.
        if (parsed is JsonObject problem) problem.Remove("traceId");

        return parsed;
    }
}

public sealed record Exchange(string Request, int Status, JsonNode? Body);
