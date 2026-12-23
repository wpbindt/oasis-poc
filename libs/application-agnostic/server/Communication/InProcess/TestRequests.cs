using Oasis.Server.Messaging;

namespace Oasis.Server.Communication.InProcess;

internal sealed record Greet(string Name) : IRequest<GreetResponse>;

internal sealed record GreetResponse(string Greeting) : IResponse;

internal sealed class GreetHandler : IRequestHandler<Greet, GreetResponse>
{
    public Task<GreetResponse> Handle(Greet request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new GreetResponse($"Hello {request.Name}"));
    }
}

internal sealed record Salute(string Name) : IRequest<SaluteResponse>;

internal sealed record SaluteResponse(string Salutation) : IResponse;

internal sealed class SalutationHandler : IRequestHandler<Salute, SaluteResponse>
{
    public Task<SaluteResponse> Handle(Salute request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new SaluteResponse($"Greetings {request.Name}"));
    }
}

internal sealed record DependencyIsInjectedCommand() : IRequest<DependencyIsInjectedResponse>;
internal sealed record DependencyIsInjectedResponse(string expected) : IResponse;

internal sealed record Dependency(string expected);

internal sealed class DependencyIsInjectedHandler(Dependency dependency) : IRequestHandler<DependencyIsInjectedCommand, DependencyIsInjectedResponse>
{
    public async Task<DependencyIsInjectedResponse> Handle(DependencyIsInjectedCommand request, CancellationToken cancellationToken)
    {
        return new DependencyIsInjectedResponse(dependency.expected);
    }
}

internal sealed record ScopedDependencyCommand() : IRequest<ScopedDependencyResponse>;
internal sealed record ScopedDependencyResponse(ScopedDependency Dependency) : IResponse;

internal sealed class ScopedDependency
{
}

internal sealed class ScopedDependencyHandler(ScopedDependency dependency) : IRequestHandler<ScopedDependencyCommand, ScopedDependencyResponse>
{
    public Task<ScopedDependencyResponse> Handle(ScopedDependencyCommand request, CancellationToken cancellationToken)
    {
        return Task.FromResult(new ScopedDependencyResponse(dependency));
    }
}

internal sealed record Refuse() : IRequest<RefuseResponse>;
internal sealed record RefuseResponse() : IResponse;

internal sealed class RefusingHandler : IRequestHandler<Refuse, RefuseResponse>
{
    public Task<RefuseResponse> Handle(Refuse request, CancellationToken cancellationToken)
    {
        throw new ArgumentException("not allowed");
    }
}
