using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace 康田簽到系統.Services
{
    public class LineNotifier : ILineNotifier
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly string _accessToken;

        public LineNotifier(IHttpClientFactory httpClientFactory, IConfiguration config)
        {
            _httpClientFactory = httpClientFactory;
            _accessToken = config["Line:ChannelAccessToken"] ?? string.Empty;
        }

        // userId: 家長的 LINE User ID（格式：U + 32 位英數字）
        public async Task NotifyAsync(string userId, string message)
        {
            if (string.IsNullOrEmpty(userId) || string.IsNullOrEmpty(_accessToken)) return;

            var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);

            var payload = new
            {
                to = userId,
                messages = new[] { new { type = "text", text = message } }
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            var res = await client.PostAsync("https://api.line.me/v2/bot/message/push", content);
            res.EnsureSuccessStatusCode();
        }
    }
}
