using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Monitoring.IoT.Client;

public sealed class ClientSettings
{
    public string ApiBaseUrl { get; init; } = "";
    public long DeviceId { get; init; }
    public long ProfileId { get; init; }
    public long AssignmentId { get; init; }
    public int IntervalSeconds { get; init; }
    public int TimeoutSeconds { get; init; }
    public int MaxAttempts { get; init; }
    public int RetryDelaySeconds { get; init; }
    public int WindowSize { get; init; }
    public double? TemperatureC { get; init; }
    public double? VoltageV { get; init; }
    public bool? EnclosureOpen { get; init; }
    public double TemperatureHigh { get; init; }
    public double TemperatureCritical { get; init; }
    public double VoltageLow { get; init; }
    public double VoltageCritical { get; init; }

    public static async Task<ClientSettings> LoadAsync(
        string path,
        CancellationToken cancellationToken = default,
        IReadOnlyDictionary<string, string?>? overrides = null
    )
    {
        await using var stream = File.OpenRead(path);
        var settings = await JsonSerializer.DeserializeAsync<ClientSettings>(
            stream,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true },
            cancellationToken
        );
        if (settings is null)
        {
            throw new InvalidDataException("Configuration is empty.");
        }

        settings = ApplyOverrides(settings, overrides ?? new Dictionary<string, string?>());
        var errors = settings.Validate();
        if (errors.Count != 0)
        {
            throw new InvalidDataException(string.Join(Environment.NewLine, errors));
        }

        return settings;
    }

    public static ClientSettings ApplyOverrides(ClientSettings settings, IReadOnlyDictionary<string, string?> overrides)
    {
        var json = JsonSerializer.SerializeToNode(settings)!.AsObject();
        foreach (var entry in overrides)
        {
            var property = typeof(ClientSettings).GetProperties()
                .SingleOrDefault(item => item.Name.Equals(entry.Key, StringComparison.OrdinalIgnoreCase));
            if (property is null || entry.Value is null)
            {
                throw new InvalidDataException($"Unknown or missing IoT setting: {entry.Key}.");
            }

            var type = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            if (entry.Value.Equals("null", StringComparison.OrdinalIgnoreCase) &&
                Nullable.GetUnderlyingType(property.PropertyType) is not null)
            {
                json[property.Name] = null;
            }
            else if (type == typeof(string))
            {
                json[property.Name] = entry.Value;
            }
            else if (type == typeof(bool) && bool.TryParse(entry.Value, out var boolean))
            {
                json[property.Name] = boolean;
            }
            else if (type == typeof(int) &&
                int.TryParse(entry.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var integer))
            {
                json[property.Name] = integer;
            }
            else if (type == typeof(long) &&
                long.TryParse(entry.Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number))
            {
                json[property.Name] = number;
            }
            else if (type == typeof(double) &&
                double.TryParse(entry.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var real) &&
                double.IsFinite(real))
            {
                json[property.Name] = real;
            }
            else
            {
                throw new InvalidDataException($"Invalid value for IoT setting: {entry.Key}.");
            }
        }

        return json.Deserialize<ClientSettings>() ?? throw new InvalidDataException("Configuration is empty.");
    }

    public List<string> Validate()
    {
        var errors = new List<string>();
        if (!Uri.TryCreate(ApiBaseUrl, UriKind.Absolute, out var uri) ||
            uri.Scheme is not ("http" or "https"))
        {
            errors.Add("ApiBaseUrl must be an absolute HTTP or HTTPS URL.");
        }

        if (DeviceId <= 0 || AssignmentId <= 0 || ProfileId <= 0)
        {
            errors.Add("DeviceId, AssignmentId and ProfileId must be positive.");
        }

        if (IntervalSeconds is < 1 or > 86400 || TimeoutSeconds is < 1 or > 300 ||
            MaxAttempts is < 1 or > 10 || RetryDelaySeconds is < 0 or > 300 || WindowSize is < 1 or > 1000)
        {
            errors.Add("Interval, timeout, retry and window values are outside supported ranges.");
        }

        if (!double.IsFinite(TemperatureHigh) || !double.IsFinite(TemperatureCritical) ||
            !double.IsFinite(VoltageLow) || !double.IsFinite(VoltageCritical) ||
            TemperatureHigh >= TemperatureCritical || VoltageCritical >= VoltageLow)
        {
            errors.Add("Thresholds must be finite and ordered: high < critical, critical voltage < low.");
        }

        return errors;
    }
}
