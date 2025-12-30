using System.Text;
using System.Text.Json;
using CLOOPS.NATS.Attributes;
using CLOOPS.NATS.Meta;
using Microsoft.Extensions.Logging;
using NATS.Client.Core;

namespace WeatherService.controllers;

public class WeatherController
{
    private readonly ILogger<WeatherController> _logger;

    public WeatherController(ILogger<WeatherController> logger)
    {
        _logger = logger;
    }

    [NatsConsumer(_subject: "weather.request")]
    public async Task<NatsAck> GetWeather(NatsMsg<byte[]> msg, CancellationToken ct = default)
    {
        try
        {
            if (msg.Data == null || msg.Data.Length == 0)
            {
                return Reply(new { error = "City is required" });
            }

            // 🔥 ALWAYS treat payload as plain text
            var city = Encoding.UTF8.GetString(msg.Data).Trim();

            if (string.IsNullOrWhiteSpace(city))
            {
                return Reply(new { error = "City cannot be empty" });
            }

            var url = $"https://wttr.in/{Uri.EscapeDataString(city)}?format=j2";

            using var http = new HttpClient();
            http.DefaultRequestHeaders.UserAgent.ParseAdd("WeatherService/1.0");

            var response = await http.GetAsync(url, ct);

            if (!response.IsSuccessStatusCode)
            {
                return Reply(new { error = "Failed to fetch weather" });
            }

            var weatherJson = await response.Content.ReadAsStringAsync(ct);

            var weather = JsonDocument.Parse(weatherJson).RootElement;
            return Reply(new { weather });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Weather request failed");
            return Reply(new { error = ex.Message });
        }
    }

    private static NatsAck Reply(object payload)
        => new NatsAck(true, payload);
}
