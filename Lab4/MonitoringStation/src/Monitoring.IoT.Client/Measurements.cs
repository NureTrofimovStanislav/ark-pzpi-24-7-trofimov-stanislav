namespace Monitoring.IoT.Client;

public sealed record Measurements(double? TemperatureC, double? VoltageV, bool? EnclosureOpen);

public sealed record ProcessedMeasurements(
    double? TemperatureC,
    double? VoltageV,
    bool? EnclosureOpen,
    bool SelfTestPassed,
    string QualityCode,
    string QualityNote
);

public sealed class MeasurementProcessor(ClientSettings settings)
{
    private readonly Queue<double> temperatures = new();
    private readonly Queue<double> voltages = new();

    public ProcessedMeasurements Process(Measurements sample)
    {
        var issues = new List<string>();
        var temperature = Average(sample.TemperatureC, temperatures);
        var voltage = Average(sample.VoltageV, voltages);
        var healthy = temperature is not null && voltage is not null && sample.EnclosureOpen is not null;

        if (temperature is null)
        {
            issues.Add("Temperature source unavailable or invalid");
        }
        else if (Math.Max(sample.TemperatureC.GetValueOrDefault(), temperature.Value) >= settings.TemperatureCritical)
        {
            issues.Add("Critical temperature");
        }
        else if (Math.Max(sample.TemperatureC.GetValueOrDefault(), temperature.Value) >= settings.TemperatureHigh)
        {
            issues.Add("High temperature");
        }

        if (voltage is null)
        {
            issues.Add("Voltage source unavailable or invalid");
        }
        else if (Math.Min(sample.VoltageV.GetValueOrDefault(), voltage.Value) <= settings.VoltageCritical)
        {
            issues.Add("Critical voltage");
        }
        else if (Math.Min(sample.VoltageV.GetValueOrDefault(), voltage.Value) <= settings.VoltageLow)
        {
            issues.Add("Low voltage");
        }

        if (sample.EnclosureOpen is null)
        {
            issues.Add("Enclosure source unavailable");
        }
        else if (sample.EnclosureOpen.Value)
        {
            issues.Add("Enclosure open");
        }

        return new ProcessedMeasurements(
            temperature,
            voltage,
            sample.EnclosureOpen,
            healthy,
            "DemonstrationOnly",
            issues.Count == 0 ? "No deviations" : string.Join("; ", issues)
        );
    }

    private double? Average(double? reading, Queue<double> values)
    {
        if (reading is null || !double.IsFinite(reading.Value))
        {
            return null;
        }

        values.Enqueue(reading.Value);
        while (values.Count > settings.WindowSize)
        {
            values.Dequeue();
        }

        return values.Sum(value => value / values.Count);
    }
}
