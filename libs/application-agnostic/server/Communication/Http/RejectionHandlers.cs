using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http;

namespace Oasis.Server.Communication.Http;

/// <summary>
/// The HTTP half of the rejection contract. A service hosting its handlers behind
/// MapCommand answers a refused request with a 400 ValidationProblem, which is exactly
/// what HttpServiceCommunicator reads back into a RequestRejected. Both hosts use this
/// same handler, so the body cannot drift between them.
/// </summary>
public sealed class InvalidRequestHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not ArgumentException invalid)
        {
            return false;
        }

        await Results.ValidationProblem(new Dictionary<string, string[]>
        {
            [invalid.ParamName ?? "request"] = [RequestRejected.Reason(invalid)],
        }).ExecuteAsync(context);

        return true;
    }
}

/// <summary>
/// A rejection relayed from a service on the far side of an IServiceCommunicator. The
/// communicator has already flattened the transport difference away, so this renders
/// identically whether the service answered in process or over HTTP.
/// </summary>
public sealed class RequestRejectedHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not RequestRejected rejected)
        {
            return false;
        }

        await Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["request"] = [rejected.Message],
        }).ExecuteAsync(context);

        return true;
    }
}
