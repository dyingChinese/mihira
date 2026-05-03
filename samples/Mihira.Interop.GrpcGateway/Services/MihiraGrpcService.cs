using Grpc.Core;

namespace Mihira.Interop.GrpcGateway.Services;

public sealed class MihiraGrpcService : Mihira.MihiraBase
{
    public override Task<GetVersionReply> GetVersion(GetVersionRequest request, ServerCallContext context)
        => Task.FromResult(new GetVersionReply { Version = "0.1.0-dev" });

    public override Task<AddReply> Add(AddRequest request, ServerCallContext context)
        => Task.FromResult(new AddReply { Result = request.A + request.B });
}

