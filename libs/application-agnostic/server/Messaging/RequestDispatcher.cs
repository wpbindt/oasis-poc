namespace Oasis.Server.Messaging;

public class RequestDispatcher
{
    private readonly Dictionary<Type, Func<IServiceProvider, object, CancellationToken, Task<IResponse>>> handlers = [];

    public async Task<TResponse> Dispatch<TResponse>(IServiceProvider scope, IRequest<TResponse> request, CancellationToken cancellationToken)
        where TResponse : IResponse
    {
        if (!handlers.TryGetValue(request.GetType(), out var handle))
        {
            throw new UnknownRequest();
        }

        return (TResponse)await handle(scope, request, cancellationToken);
    }

    public void Register<TRequest, TResponse, THandler>()
    where THandler : IRequestHandler<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : IResponse
    {
        handlers[typeof(TRequest)] = async (IServiceProvider scoped, object request, CancellationToken cancellationToken) =>
        {
            var handler = (THandler)scoped.GetService(typeof(THandler))!;
            return (IResponse)await handler.Handle((TRequest)request, cancellationToken);
        };
    }
}
