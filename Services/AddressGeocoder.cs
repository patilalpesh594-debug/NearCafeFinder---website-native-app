using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace NearCafeFinder.Services;

public sealed class AddressGeocoder
{
    private static readonly SemaphoreSlim RequestGate = new(1, 1);
    private static DateTimeOffset _lastRequestAt;
    private readonly HttpClient _httpClient;

    public AddressGeocoder(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<(double Latitude, double Longitude)?> FindCoordinatesAsync(
        string address,
        CancellationToken cancellationToken)
    {
        await RequestGate.WaitAsync(cancellationToken);
        try
        {
            var delay = TimeSpan.FromSeconds(1) - (DateTimeOffset.UtcNow - _lastRequestAt);
            if (delay > TimeSpan.Zero)
            {
                await Task.Delay(delay, cancellationToken);
            }

            _lastRequestAt = DateTimeOffset.UtcNow;
            var query = Uri.EscapeDataString(address);
            var url = $"https://nominatim.openstreetmap.org/search?format=jsonv2&limit=1&countrycodes=in&q={query}";
            var locations = await _httpClient.GetFromJsonAsync<List<GeocodingResult>>(url, cancellationToken);
            var location = locations?.FirstOrDefault();
            if (location == null)
            {
                return null;
            }

            if (!double.TryParse(location.Latitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var latitude)
                || !double.TryParse(location.Longitude, NumberStyles.Float, CultureInfo.InvariantCulture, out var longitude))
            {
                throw new InvalidDataException("The geocoding service returned invalid coordinates.");
            }

            return (latitude, longitude);
        }
        finally
        {
            RequestGate.Release();
        }
    }

    private sealed class GeocodingResult
    {
        [JsonPropertyName("lat")]
        public string Latitude { get; set; } = "";

        [JsonPropertyName("lon")]
        public string Longitude { get; set; } = "";
    }
}
