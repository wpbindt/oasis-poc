using Microsoft.AspNetCore.Diagnostics;
using Oasis.Repository;

namespace Oasis.Legacy.Api;

internal sealed class UnknownEntityHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is not UnknownEntity)
        {
            return false;
        }

        await Results.Problem(statusCode: StatusCodes.Status404NotFound, title: "Not Found").ExecuteAsync(context);

        return true;
    }
}
