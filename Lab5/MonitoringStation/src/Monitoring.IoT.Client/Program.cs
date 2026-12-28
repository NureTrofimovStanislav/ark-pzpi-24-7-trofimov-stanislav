using Monitoring.IoT.Client;
using System.Collections;
using System.Runtime.InteropServices;

var settingsPath = args.Length > 0 ? args[0] : Path.Combine(AppContext.BaseDirectory, "appsettings.json");
using var cancellation = new CancellationTokenSource();
using var termination = OperatingSystem.IsWindows()
    ? null
    : PosixSignalRegistration.Create(PosixSignal.SIGTERM, context =>
    {
        context.Cancel = true;
        cancellation.Cancel();
    });
Console.CancelKeyPress += (_, eventArgs) =>
{
    eventArgs.Cancel = true;
    cancellation.Cancel();
};

try
{
    var overrides = Environment.GetEnvironmentVariables()
        .Cast<DictionaryEntry>()
        .Where(entry => entry.Key is string key && key.StartsWith("IOT__", StringComparison.OrdinalIgnoreCase))
        .ToDictionary(
            entry => ((string)entry.Key)[5..],
            entry => entry.Value?.ToString(),
            StringComparer.OrdinalIgnoreCase
        );
    var settings = await ClientSettings.LoadAsync(settingsPath, cancellation.Token, overrides);
    var token = Environment.GetEnvironmentVariable("MONITORING_IOT_TOKEN");
    if (string.IsNullOrWhiteSpace(token))
    {
        Console.Error.WriteLine("Set MONITORING_IOT_TOKEN to a valid access token.");
        return 1;
    }

    using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(settings.TimeoutSeconds) };
    var processor = new MeasurementProcessor(settings);
    var sender = new TelemetrySender(client, settings, token);
    var loop = new MonitoringLoop(settings, processor, sender);
    await loop.RunAsync(cancellation.Token);
    return 0;
}
catch (OperationCanceledException) when (cancellation.IsCancellationRequested)
{
    Console.WriteLine("Client stopped.");
    return 0;
}
catch (Exception exception) when (exception is IOException or System.Text.Json.JsonException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Configuration error: {exception.Message}");
    return 1;
}
