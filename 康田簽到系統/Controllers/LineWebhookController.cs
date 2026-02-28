using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace 康田簽到系統.Controllers
{
    [Route("api/line")]
    [ApiController]
    public class LineWebhookController : ControllerBase
    {
        private readonly IConfiguration _config;
        private readonly ILogger<LineWebhookController> _logger;
        private readonly IHttpClientFactory _httpFactory;

        public LineWebhookController(IConfiguration config, ILogger<LineWebhookController> logger, IHttpClientFactory httpFactory)
        {
            _config = config;
            _logger = logger;
            _httpFactory = httpFactory;
        }

        [HttpPost("webhook")]
        public async Task<IActionResult> Webhook()
        {
            using var reader = new StreamReader(Request.Body, Encoding.UTF8);
            var body = await reader.ReadToEndAsync();

            // 驗證 LINE 簽名，防止偽造請求
            var signature = Request.Headers["X-Line-Signature"].FirstOrDefault();
            var secret = _config["Line:ChannelSecret"] ?? string.Empty;
            if (!VerifySignature(body, signature, secret))
            {
                _logger.LogWarning("LINE 簽名驗證失敗");
                return Unauthorized();
            }

            try
            {
                using var doc = JsonDocument.Parse(body);
                if (!doc.RootElement.TryGetProperty("events", out var events)) return Ok();

                foreach (var ev in events.EnumerateArray())
                {
                    var type = ev.GetProperty("type").GetString();

                    // 取得傳送者的 LINE User ID
                    var userId = ev.TryGetProperty("source", out var src) &&
                                 src.TryGetProperty("userId", out var uid)
                        ? uid.GetString() : null;

                    if (userId != null)
                        _logger.LogInformation("LINE 事件: {Type}, User ID: {UserId}", type, userId);

                    // 當家長傳訊息給機器人時，回覆其 User ID，方便管理員設定綁定
                    if (type == "message" && userId != null)
                    {
                        var replyToken = ev.TryGetProperty("replyToken", out var rt) ? rt.GetString() : null;
                        if (replyToken != null)
                        {
                            var replyMsg = $"您的 LINE User ID 是：\n{userId}\n\n請將此 ID 提供給補習班管理員，以便設定到課通知。";
                            await ReplyAsync(replyToken, replyMsg);
                        }
                    }
                }
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "解析 LINE Webhook 失敗");
            }

            return Ok();
        }

        // 驗證 LINE 的 HMAC-SHA256 簽名
        private static bool VerifySignature(string body, string? signature, string secret)
        {
            if (string.IsNullOrEmpty(signature) || string.IsNullOrEmpty(secret)) return false;

            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var computed = Convert.ToBase64String(hmac.ComputeHash(Encoding.UTF8.GetBytes(body)));

            return CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(computed),
                Encoding.UTF8.GetBytes(signature));
        }

        // 回覆訊息給使用者
        private async Task ReplyAsync(string replyToken, string message)
        {
            var accessToken = _config["Line:ChannelAccessToken"] ?? string.Empty;
            if (string.IsNullOrEmpty(accessToken)) return;

            var client = _httpFactory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var payload = new
            {
                replyToken,
                messages = new[] { new { type = "text", text = message } }
            };

            var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
            await client.PostAsync("https://api.line.me/v2/bot/message/reply", content);
        }
    }
}
