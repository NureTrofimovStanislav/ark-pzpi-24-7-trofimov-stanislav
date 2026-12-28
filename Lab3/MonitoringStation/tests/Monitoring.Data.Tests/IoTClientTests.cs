using System.Net;
using System.Text.Json;
using Monitoring.IoT.Client;

namespace Monitoring.Data.Tests;

public sealed class IoTClientTests
{
    [Fact]
    public async Task ConfigurationLoadsFromJson()
    {
        var path = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(Settings()));

            var settings = await ClientSettings.LoadAsync(path);

            Assert.Equal(1, settings.DeviceId);
            Assert.Empty(settings.Validate());
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public async Task InvalidConfigurationFailsLoading()
    {
        var path = Path.GetTempFileName();
        try
        {
            await File.WriteAllTextAsync(path, "{}");

            await Assert.ThrowsAsync<InvalidDataException>(() => ClientSettings.LoadAsync(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void InvalidSettingsAreRejected()
    {
        var settings = new ClientSettings { ApiBaseUrl = "invalid", WindowSize = 0 };

        Assert.NotEmpty(settings.Validate());
    }

    [Theory]
    [InlineData(25, 12, false, true, "No deviations")]
    [InlineData(35, 11, false, true, "High temperature")]
    [InlineData(45, 10, true, true, "Critical temperature")]
    public void ProcessingClassifiesDemonstrationValues(
        double temperature,
        double voltage,
        bool enclosure,
        bool expectedSelfTest,
        string expectedMessage
    )
    {
        var processor = new MeasurementProcessor(Settings());

        var result = processor.Process(new Measurements(temperature, voltage, enclosure));

        Assert.Equal(expectedSelfTest, result.SelfTestPassed);
        Assert.Contains(expectedMessage, result.QualityNote);
        Assert.Equal("DemonstrationOnly", result.QualityCode);
    }

    [Fact]
    public void MissingAndNonfiniteInputsFailSelfDiagnosis()
    {
        var processor = new MeasurementProcessor(Settings());

        var result = processor.Process(new Measurements(double.NaN, null, null));

        Assert.False(result.SelfTestPassed);
        Assert.Null(result.TemperatureC);
        Assert.Null(result.VoltageV);
        Assert.Null(result.EnclosureOpen);
    }

    [Fact]
    public void MovingAverageUsesLastConfiguredSamples()
    {
        var processor = new MeasurementProcessor(Settings());
        processor.Process(new Measurements(10, 12, false));
        processor.Process(new Measurements(20, 12, false));

        var result = processor.Process(new Measurements(30, 12, false));

        Assert.Equal(25, result.TemperatureC);
    }

    [Fact]
    public void CriticalSingleSampleIsNotHiddenByTheAverage()
    {
        var processor = new MeasurementProcessor(Settings());
        processor.Process(new Measurements(20, 12, false));

        var result = processor.Process(new Measurements(50, 9, false));

        Assert.Equal(35, result.TemperatureC);
        Assert.Contains("Critical temperature", result.QualityNote);
        Assert.Contains("Critical voltage", result.QualityNote);
    }

    [Fact]
    public void TelemetryContainsContextAndNewIdentifier()
    {
        var settings = Settings();
        var sample = new MeasurementProcessor(settings).Process(new Measurements(20, 12, false));
        var now = DateTime.UtcNow;

        var first = TelemetryEvent.Create(settings, sample, now);
        var second = TelemetryEvent.Create(settings, sample, now);

        Assert.Equal(settings.DeviceId, first.DeviceId);
        Assert.Equal(now, first.ObservedAtUtc);
        Assert.NotEqual(first.EventId, second.EventId);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, 1, true)]
    [InlineData(HttpStatusCode.BadRequest, 1, false)]
    [InlineData(HttpStatusCode.ServiceUnavailable, 3, false)]
    public async Task SenderRetriesOnlyTransientResponses(HttpStatusCode status, int expectedCount, bool expected)
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(status));
        using var client = new HttpClient(handler);
        var sender = new TelemetrySender(client, Settings(), "test-token");
        var telemetry = Event();

        var result = await sender.SendAsync(telemetry, CancellationToken.None);

        Assert.Equal(expected, result);
        Assert.Equal(expectedCount, handler.Bodies.Count);
        Assert.All(handler.Bodies, body => Assert.Contains(telemetry.EventId, body));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task SenderLimitsConnectionFailuresAndTimeouts(bool timeout)
    {
        var handler = new RecordingHandler(_ => timeout
            ? throw new TaskCanceledException()
            : throw new HttpRequestException("offline"));
        using var client = new HttpClient(handler);
        var sender = new TelemetrySender(client, Settings(), "test-token");

        var result = await sender.SendAsync(Event(), CancellationToken.None);

        Assert.False(result);
        Assert.Equal(3, handler.Bodies.Count);
    }

    [Fact]
    public async Task SenderReusesEventWhenRetrySucceeds()
    {
        var handler = new RecordingHandler(attempt =>
            new HttpResponseMessage(attempt == 1 ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK));
        using var client = new HttpClient(handler);
        var sender = new TelemetrySender(client, Settings(), "test-token");
        var telemetry = Event();

        var sent = await sender.SendAsync(telemetry, CancellationToken.None);

        Assert.True(sent);
        Assert.Equal(2, handler.Bodies.Count);
        Assert.Equal(handler.Bodies[0], handler.Bodies[1]);
    }

    [Fact]
    public async Task LoopHonoursCancellation()
    {
        var settings = Settings();
        using var client = new HttpClient(new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)));
        var loop = new MonitoringLoop(settings, new MeasurementProcessor(settings),
            new TelemetrySender(client, settings, "test-token"));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        await loop.RunAsync(cancellation.Token);
    }

    private static ClientSettings Settings()
    {
        return new ClientSettings
        {
            ApiBaseUrl = "http://localhost:5187/",
            DeviceId = 1,
            AssignmentId = 1,
            ProfileId = 1,
            IntervalSeconds = 1,
            TimeoutSeconds = 1,
            MaxAttempts = 3,
            RetryDelaySeconds = 0,
            WindowSize = 2,
            TemperatureHigh = 35,
            TemperatureCritical = 45,
            VoltageLow = 11,
            VoltageCritical = 10
        };
    }

    private static TelemetryEvent Event()
    {
        return TelemetryEvent.Create(
            Settings(),
            new ProcessedMeasurements(20, 12, false, true, "DemonstrationOnly", "No deviations"),
            DateTime.UtcNow
        );
    }

    private sealed class RecordingHandler(Func<int, HttpResponseMessage> response) : HttpMessageHandler
    {
        public List<string> Bodies { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken
        )
        {
            Bodies.Add(await request.Content!.ReadAsStringAsync(cancellationToken));
            return response(Bodies.Count);
        }
    }
}
