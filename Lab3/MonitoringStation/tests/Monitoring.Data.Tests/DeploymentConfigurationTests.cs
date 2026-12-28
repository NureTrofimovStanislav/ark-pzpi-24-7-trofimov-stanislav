using Monitoring.IoT.Client;

namespace Monitoring.Data.Tests;

public sealed class DeploymentConfigurationTests
{
    [Fact]
    public void EnvironmentOverridesChangeClientContextWithoutChangingSourceSettings()
    {
        var original = new ClientSettings
        {
            ApiBaseUrl = "http://localhost:5187/",
            DeviceId = 1,
            ProfileId = 1,
            AssignmentId = 1,
            IntervalSeconds = 10,
            TimeoutSeconds = 5,
            MaxAttempts = 3,
            RetryDelaySeconds = 2,
            WindowSize = 5,
            TemperatureHigh = 35,
            TemperatureCritical = 45,
            VoltageLow = 11,
            VoltageCritical = 10
        };
        var overrides = new Dictionary<string, string?>
        {
            ["ApiBaseUrl"] = "http://api:8080/",
            ["DeviceId"] = "7",
            ["TemperatureC"] = "24.5",
            ["EnclosureOpen"] = "true"
        };

        var configured = ClientSettings.ApplyOverrides(original, overrides);

        Assert.Equal("http://api:8080/", configured.ApiBaseUrl);
        Assert.Equal(7, configured.DeviceId);
        Assert.Equal(24.5, configured.TemperatureC);
        Assert.True(configured.EnclosureOpen);
        Assert.Equal(1, original.DeviceId);
        Assert.Empty(configured.Validate());
    }

    [Theory]
    [InlineData("DeviceId", "abc")]
    [InlineData("IntervalSeconds", "1.5")]
    [InlineData("EnclosureOpen", "yes")]
    [InlineData("UnknownSetting", "1")]
    public void InvalidEnvironmentOverridesAreRejected(string key, string value)
    {
        var overrides = new Dictionary<string, string?> { [key] = value };

        Assert.Throws<InvalidDataException>(() => ClientSettings.ApplyOverrides(new ClientSettings(), overrides));
    }

    [Fact]
    public void NullableSensorValueCanBeExplicitlyUnavailable()
    {
        var settings = new ClientSettings { TemperatureC = 20 };
        var overrides = new Dictionary<string, string?> { ["TemperatureC"] = "null" };

        var configured = ClientSettings.ApplyOverrides(settings, overrides);

        Assert.Null(configured.TemperatureC);
    }
}
