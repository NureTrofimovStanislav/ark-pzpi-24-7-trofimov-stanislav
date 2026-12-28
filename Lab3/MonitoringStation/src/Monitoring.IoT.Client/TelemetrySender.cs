using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Monitoring.IoT.Client;

public sealed class TelemetrySender(HttpClient client, ClientSettings settings, string token)
{
    public async Task<bool> SendAsync(TelemetryEvent telemetry, CancellationToken cancellationToken)
    {
        for (var attempt = 1; attempt <= settings.MaxAttempts; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(new Uri(settings.ApiBaseUrl), "api/telemetry/"));
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
                request.Content = JsonContent.Create(telemetry);
                using var response = await client.SendAsync(request, cancellationToken);
                if (response.IsSuccessStatusCode)
                {
                    return true;
                }

                var transient = response.StatusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests ||
                    (int)response.StatusCode >= 500;
                Console.WriteLine($"Telemetry rejected: HTTP {(int)response.StatusCode}.");
                if (!transient)
                {
                    return false;
                }
            }
            catch (HttpRequestException exception)
            {
                Console.WriteLine($"Connection error: {exception.Message}");
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                Console.WriteLine("Telemetry request timed out.");
            }

            if (attempt < settings.MaxAttempts)
            {
                await Task.Delay(TimeSpan.FromSeconds(settings.RetryDelaySeconds), cancellationToken);
            }
        }

        return false;
    }
}
