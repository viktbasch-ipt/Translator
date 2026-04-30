using System.Text;
using System.Text.Json;
using System.Net.Http.Headers;

namespace BotApp.Services
{
    public class OpenAIService
    {
        private readonly HttpClient _httpClient;
        private readonly string _model = "gpt-4o-mini";

        public OpenAIService(string apiKey)
        {
            _httpClient = new HttpClient();
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", apiKey);
        }

        public async Task<string> GetTranslation(string text)
        {
            var requestBody = new
            {
                model = _model,
                input = $"Ти — експерт із лінгвістики та професійний перекладач між українською та польською мовами. " +
                $"Твоє завдання: перекладати текст максимально точно, зберігаючи правильну граматику, пунктуацію та природний стиль мовлення. " +
                $"Якщо текст українською — переклади на польську. Якщо польською — на українську. " +
                $"Надай тільки текст перекладу без  пояснень: {text}"
            };

            var json = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync("https://api.openai.com/v1/responses", content);
                var responseText = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    return $"Помилка API: {response.StatusCode}";
                }

                using var doc = JsonDocument.Parse(responseText);
                var root = doc.RootElement;

                if (root.TryGetProperty("output", out var outputArray) && outputArray.GetArrayLength() > 0)
                {
                    var firstOutput = outputArray[0];
                    if (firstOutput.TryGetProperty("content", out var contentArray) && contentArray.GetArrayLength() > 0)
                    {
                        var firstContent = contentArray[0];
                        if (firstContent.TryGetProperty("text", out var resultText) && resultText.ValueKind == JsonValueKind.String)
                        {
                            return resultText.GetString() ?? "Порожній текст";
                        }
                    }
                }

                return "Помилка: Не вдалося знайти текст перекладу у відповіді.";
            }
            catch (Exception ex)
            {
                return $"Помилка з'єднання: {ex.Message}";
            }
        }
    }
}