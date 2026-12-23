using Oasis.Server.Messaging;

namespace Oasis.Identity.Contracts;

// The request type's name is the route the HttpServiceCommunicator posts to and
// the route CommandEndpoints.MapCommand serves, so renaming one of these records
// is a wire-breaking change.

public sealed record CreateUser(string Name) : IRequest<CreateUserResponse>;
public sealed record CreateUserResponse(Guid Id, string Name) : IResponse;

public sealed record GetUser(Guid Id) : IRequest<GetUserResponse>;
public sealed record GetUserResponse(Guid Id, string Name) : IResponse;
