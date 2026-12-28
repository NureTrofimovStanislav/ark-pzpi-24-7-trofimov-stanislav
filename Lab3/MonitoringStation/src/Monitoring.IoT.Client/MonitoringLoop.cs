namespace Monitoring.IoT.Client;

public sealed class MonitoringLoop(ClientSettings settings, MeasurementProcessor processor, TelemetrySender sender)
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var observed = DateTime.UtcNow;
            var readings = new Measurements(settings.TemperatureC, settings.VoltageV, settings.EnclosureOpen);
            var processed = processor.Process(readings);
            var telemetry = TelemetryEvent.Create(settings, processed, observed);

            Console.WriteLine($"Self-test: {processed.SelfTestPassed}; {processed.QualityNote}");
            var sent = await sender.SendAsync(telemetry, cancellationToken);
            Console.WriteLine(sent ? "Telemetry accepted." : "Telemetry not delivered.");
            await Task.Delay(TimeSpan.FromSeconds(settings.IntervalSeconds), cancellationToken);
        }
    }
}
