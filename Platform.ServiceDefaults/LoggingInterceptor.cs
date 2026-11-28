using System.Diagnostics;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Microsoft.Extensions.Logging;
namespace Platform.ServiceDefaults;
public sealed class LoggingInterceptor(ILogger<LoggingInterceptor> logger) : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest,TResponse>(TRequest request,ServerCallContext context,UnaryServerMethod<TRequest,TResponse> continuation)
    {
        var sw=Stopwatch.StartNew(); var status=StatusCode.OK;
        var correlation=context.RequestHeaders.FirstOrDefault(x=>x.Key=="x-correlation-id")?.Value;
        var method=context.Method.Trim('/').Split('/');
        Activity.Current?.SetTag("rpc.system","grpc"); Activity.Current?.SetTag("rpc.service",method[0]);
        if(method.Length>1) Activity.Current?.SetTag("rpc.method",method[1]);
        try { return await continuation(request,context); }
        catch(RpcException ex) { status=ex.StatusCode; logger.LogWarning(ex,"RPC failed {Status}",status); throw; }
        catch(OperationCanceledException) { status=context.Deadline<=DateTime.UtcNow?StatusCode.DeadlineExceeded:StatusCode.Cancelled; throw new RpcException(new Status(status,"Call cancelled")); }
        catch(Exception ex) { status=StatusCode.Internal; logger.LogError("RPC unexpected {ErrorType}",ex.GetType().Name); throw new RpcException(new Status(status,"Internal error")); }
        finally { Activity.Current?.SetTag("rpc.grpc.status_code",(int)status); logger.LogInformation("gRPC {Method} from {Peer} {Status} {ElapsedMs} ms {CorrelationId}",context.Method,context.Peer,status,sw.Elapsed.TotalMilliseconds,correlation); }
    }
}
