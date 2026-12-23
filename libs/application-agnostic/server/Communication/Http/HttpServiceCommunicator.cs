using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Oasis.Server.Messaging;

namespace Oasis.Server.Communication.Http;

public sealed class HttpServiceCommunicator<TTenant>(HttpClient backend) : IServiceCommunicator<TTenant>
    where TTenant : notnull
{
    public async Task<TResponse> Send<TResponse>(TTenant tenant, IRequest<TResponse> request, CancellationToken cancellationToken)
        where TResponse : IResponse
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, $"/{request.GetType().Name}")
        {
            Content = JsonContent.Create(request, request.GetType()),
        };
        message.Headers.Add(TenantHeader.Name, tenant.ToString());

        var response = await backend.SendAsync(message, cancellationToken);

        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            throw new RequestRejected(await Reason(response, cancellationToken));
        }

        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<TResponse>(cancellationToken))!;
    }

    /// <summary>
    /// The in-process communicator rejects with the bare message the handler threw. A
    /// service reached over HTTP wraps that message in a ValidationProblemDetails body,
    /// so unwrap it again — otherwise the same rejection reads differently depending on
    /// where the service happens to be running, and callers cannot be moved across the
    /// seam without changing behaviour.
    /// </summary>
    static async Task<string> Reason(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        try
        {
            var problem = System.Text.Json.JsonSerializer.Deserialize<ValidationProblemDetails>(body);
            var reasons = problem?.Errors.Values.SelectMany(messages => messages).ToList();

            return reasons is { Count: > 0 } ? string.Join(" ", reasons) : body;
        }
        catch (System.Text.Json.JsonException)
        {
            return body;
        }
    }
}
