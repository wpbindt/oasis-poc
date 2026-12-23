namespace Oasis.Server.Messaging;

public interface IResponse {}

public interface IRequest<TResponse> where TResponse : IResponse {}

public interface IRequestHandler<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
    where TResponse : IResponse
{
    Task<TResponse> Handle(TRequest request, CancellationToken cancellationToken);
}
