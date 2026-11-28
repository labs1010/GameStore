using System.Diagnostics;
using System.Text;
using OpenTelemetry;
using OpenTelemetry.Context.Propagation;
using RabbitMQ.Client;
namespace Platform.EventBus;
public static class TracePropagation
{
    public static readonly ActivitySource Source = new("Platform.Messaging");
    private static readonly TextMapPropagator Propagator = new CompositeTextMapPropagator(new TextMapPropagator[] { new TraceContextPropagator(), new BaggagePropagator() });
    public static void Inject(BasicProperties props)
    {
        if (Activity.Current is not { } activity) return;
        props.Headers ??= new Dictionary<string, object?>();
        Propagator.Inject(new PropagationContext(activity.Context, Baggage.Current), props.Headers, (headers, key, value) => headers[key] = value);
    }
    public static string? Header(IDictionary<string,object?>? headers, string key) => headers != null && headers.TryGetValue(key, out var value) ? value switch { byte[] bytes => Encoding.UTF8.GetString(bytes), string text => text, _ => null } : null;
    public static PropagationContext Extract(IDictionary<string,object?>? headers) => Propagator.Extract(default, headers, (carrier, key) => Header(carrier,key) is string value ? new[] { value } : Array.Empty<string>());
}
