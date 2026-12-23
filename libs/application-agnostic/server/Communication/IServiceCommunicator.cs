using Oasis.Server.Messaging;

namespace Oasis.Server.Communication;

public interface IServiceCommunicator<TTenant> where TTenant : notnull
{
    Task<TResponse> Send<TResponse>(TTenant tenant, IRequest<TResponse> request, CancellationToken cancellationToken)
        where TResponse : IResponse;
}
