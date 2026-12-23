using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace Sajan_Gh_jobportal.Services.Payments
{
    // Talks to Khalti ePayment v2 (sandbox address is set in appsettings.json)
    public class KhaltiPaymentGateway : IPaymentGateway
    {
        private readonly HttpClient _http;
        private readonly string? _secretKey;

        public KhaltiPaymentGateway(HttpClient http, IConfiguration config)
        {
            _http = http;
            _secretKey = config["Khalti:SecretKey"];   // from user secrets
        }

        public string Name => "Khalti";

        public async Task<GatewayInitResult> InitiateAsync(GatewayInitRequest r)
        {
            if (string.IsNullOrWhiteSpace(_secretKey))
                return new GatewayInitResult(false, null, null, "The Khalti secret key is not set in user secrets.");

            var body = new Dictionary<string, object>
            {
                ["return_url"] = r.ReturnUrl,
                ["website_url"] = r.WebsiteUrl,
                ["amount"] = (long)Math.Round(r.AmountNpr * 100m),     // Khalti wants paisa
                ["purchase_order_id"] = r.OrderId,
                ["purchase_order_name"] = r.OrderName,
                ["customer_info"] = new Dictionary<string, string>
                {
                    ["name"] = r.CustomerName,
                    ["email"] = r.CustomerEmail
                }
            };

            try
            {
                using var request = BuildRequest("epayment/initiate/", body);
                using var response = await _http.SendAsync(request);
                var text = await response.Content.ReadAsStringAsync();

                // 500 and above means Khalti's own server has a problem
                if ((int)response.StatusCode >= 500)
                    return new GatewayInitResult(false, null, null,
                        "Khalti is temporarily unavailable. Please try again in a few minutes.");

                if (!response.IsSuccessStatusCode)
                    return new GatewayInitResult(false, null, null, "Khalti said: " + Shorten(text));

                using var doc = JsonDocument.Parse(text);
                var pidx = doc.RootElement.GetProperty("pidx").GetString();
                var url = doc.RootElement.GetProperty("payment_url").GetString();
                return new GatewayInitResult(true, pidx, url, null);
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or KeyNotFoundException or TaskCanceledException)
            {
                return new GatewayInitResult(false, null, null, "Could not reach Khalti. Please try again.");
            }
        }

        public async Task<GatewayVerifyResult> VerifyAsync(string pidx)
        {
            if (string.IsNullOrWhiteSpace(_secretKey))
                return new GatewayVerifyResult("Unknown", 0, null);

            try
            {
                using var request = BuildRequest("epayment/lookup/", new Dictionary<string, object> { ["pidx"] = pidx });
                using var response = await _http.SendAsync(request);
                var text = await response.Content.ReadAsStringAsync();

                // Khalti also answers HTTP 400 for "Expired" and "User canceled", with the status in the body
                using var doc = JsonDocument.Parse(text);
                var root = doc.RootElement;

                var status = root.TryGetProperty("status", out var s) && s.ValueKind == JsonValueKind.String
                    ? s.GetString() ?? "Unknown" : "Unknown";
                long total = root.TryGetProperty("total_amount", out var t) && t.ValueKind == JsonValueKind.Number
                    ? t.GetInt64() : 0;
                string? transactionId = root.TryGetProperty("transaction_id", out var x) && x.ValueKind == JsonValueKind.String
                    ? x.GetString() : null;

                return new GatewayVerifyResult(status, total, transactionId);
            }
            catch (Exception ex) when (ex is HttpRequestException or JsonException or TaskCanceledException)
            {
                // Unknown is treated as "still pending", so the provider can try again
                return new GatewayVerifyResult("Unknown", 0, null);
            }
        }

        private HttpRequestMessage BuildRequest(string path, object body)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, path)
            {
                Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json")
            };
            request.Headers.Authorization = new AuthenticationHeaderValue("Key", _secretKey);
            return request;
        }

        private static string Shorten(string text)
        {
            return text.Length <= 300 ? text : text.Substring(0, 300);
        }
    }
}