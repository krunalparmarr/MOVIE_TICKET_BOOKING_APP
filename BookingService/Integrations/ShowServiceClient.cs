using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using BookingService.Services;
using Microsoft.Extensions.Options;

namespace BookingService.Integrations;

public sealed class ShowServiceClient
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _http;
    private readonly BookingOptions _options;
    private readonly ILogger<ShowServiceClient> _logger;

    public ShowServiceClient(HttpClient http, IOptions<BookingOptions> options, ILogger<ShowServiceClient> logger)
    {
        _http = http;
        _options = options.Value;
        _logger = logger;
    }

    public Task<ShowDetailResponse> GetShowAsync(int showId, CancellationToken ct)
        => SendAsync<ShowDetailResponse>(HttpMethod.Get, $"api/shows/{showId}", null, ct);

    public Task<HoldSeatsResponse> HoldSeatsAsync(int showId, Guid holdToken, IReadOnlyList<int> seatIds, CancellationToken ct)
        => SendAsync<HoldSeatsResponse>(HttpMethod.Post, $"api/shows/{showId}/seats/hold",
            new HoldSeatsRequest(seatIds, holdToken, null), ct);

    public Task<ReleaseSeatsResponse> ReleaseSeatsAsync(int showId, Guid holdToken, IReadOnlyList<int> seatIds, CancellationToken ct)
        => SendAsync<ReleaseSeatsResponse>(HttpMethod.Post, $"api/shows/{showId}/seats/release",
            new ReleaseSeatsRequest(holdToken, seatIds), ct);

    public Task<ConfirmSeatsResponse> ConfirmSeatsAsync(int showId, Guid holdToken, IReadOnlyList<int> seatIds, CancellationToken ct)
        => SendAsync<ConfirmSeatsResponse>(HttpMethod.Post, $"api/shows/{showId}/seats/confirm",
            new ConfirmSeatsRequest(holdToken, seatIds), ct);

    private async Task<T> SendAsync<T>(HttpMethod method, string path, object? body, CancellationToken ct)
    {
        var maxAttempts = Math.Max(1, _options.HttpRetryCount);

        for (var attempt = 1; ; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(method, path);
                if (body is not null)
                {
                    request.Content = JsonContent.Create(body, options: JsonOptions);
                }

                using var response = await _http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);

                if (response.IsSuccessStatusCode)
                {
                    var result = await response.Content.ReadFromJsonAsync<T>(JsonOptions, ct);
                    return result ?? throw new ShowServiceException(
                        StatusCodes.Status502BadGateway, "InvalidResponse", "Show Service returned an empty response.");
                }

                var (code, message) = await ReadErrorAsync(response, ct);

                if (IsTransientStatus(response.StatusCode) && attempt < maxAttempts)
                {
                    _logger.LogWarning(
                        "Show Service {Method} {Path} returned {StatusCode} (attempt {Attempt}/{MaxAttempts}); retrying",
                        method, path, (int)response.StatusCode, attempt, maxAttempts);
                    await DelayAsync(attempt, ct);
                    continue;
                }

                throw new ShowServiceException((int)response.StatusCode, code, message);
            }
            catch (HttpRequestException ex)
            {
                if (attempt < maxAttempts)
                {
                    _logger.LogWarning(ex, "Show Service {Method} {Path} failed (attempt {Attempt}/{MaxAttempts}); retrying",
                        method, path, attempt, maxAttempts);
                    await DelayAsync(attempt, ct);
                    continue;
                }

                throw new ShowServiceException((int)HttpStatusCode.ServiceUnavailable, "ShowServiceUnavailable",
                    "Show Service is unavailable.", ex);
            }
            catch (TaskCanceledException ex) when (!ct.IsCancellationRequested)
            {

                if (attempt < maxAttempts)
                {
                    _logger.LogWarning("Show Service {Method} {Path} timed out (attempt {Attempt}/{MaxAttempts}); retrying",
                        method, path, attempt, maxAttempts);
                    await DelayAsync(attempt, ct);
                    continue;
                }

                throw new ShowServiceException((int)HttpStatusCode.GatewayTimeout, "ShowServiceTimeout",
                    "Show Service did not respond in time.", ex);
            }
        }
    }

    private static bool IsTransientStatus(HttpStatusCode statusCode)
        => (int)statusCode >= 500 || statusCode is HttpStatusCode.RequestTimeout or HttpStatusCode.TooManyRequests;

    private Task DelayAsync(int attempt, CancellationToken ct)
    {
        var baseDelay = Math.Max(50, _options.HttpRetryBaseDelayMs);
        var delay = baseDelay * (int)Math.Pow(2, attempt - 1);
        return Task.Delay(delay, ct);
    }

    private static async Task<(string Code, string Message)> ReadErrorAsync(HttpResponseMessage response, CancellationToken ct)
    {
        var fallbackCode = $"Http{(int)response.StatusCode}";
        try
        {
            await using var stream = await response.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;

            var code = root.TryGetProperty("code", out var codeElement) ? codeElement.GetString() : null;
            var detail = root.TryGetProperty("detail", out var detailElement) ? detailElement.GetString() : null;

            if (string.IsNullOrWhiteSpace(detail) && root.TryGetProperty("errors", out var errorsElement)
                && errorsElement.ValueKind == JsonValueKind.Object)
            {
                detail = errorsElement.EnumerateObject()
                    .SelectMany(p => p.Value.ValueKind == JsonValueKind.Array
                        ? p.Value.EnumerateArray().Select(v => v.GetString())
                        : new[] { p.Value.GetString() })
                    .FirstOrDefault(m => !string.IsNullOrWhiteSpace(m));
            }

            var title = root.TryGetProperty("title", out var titleElement) ? titleElement.GetString() : null;
            return (code ?? fallbackCode, detail ?? title ?? $"Show Service returned HTTP {(int)response.StatusCode}.");
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            return (fallbackCode, $"Show Service returned HTTP {(int)response.StatusCode}.");
        }
    }
}
