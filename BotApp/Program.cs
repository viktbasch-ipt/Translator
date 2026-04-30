using Microsoft.Extensions.Configuration;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;
using Telegram.Bot.Types.ReplyMarkups;
using BotApp.Services;
using BotApp.Models;

Console.InputEncoding = System.Text.Encoding.UTF8;
Console.OutputEncoding = System.Text.Encoding.UTF8;

var config = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
    .Build();

string? tgToken = config["BotSettings:TelegramToken"];
string? aiKey = config["BotSettings:OpenAiKey"];

if (string.IsNullOrEmpty(tgToken) || string.IsNullOrEmpty(aiKey))
{
    Console.WriteLine("Помилка.");
    return;
}

var botClient = new TelegramBotClient(tgToken);
var openAiService = new OpenAIService(aiKey);
using var cts = new CancellationTokenSource();

var mainMenu = new ReplyKeyboardMarkup(new[] {
    new KeyboardButton[] { "Інструкція ℹ️", "Перезавантажити 🔄" }
})
{ ResizeKeyboard = true };

async Task HandleUpdateAsync(ITelegramBotClient bot, Update update, CancellationToken ct)
{
    if (update.Message is not { } message) return;
    var chatId = message.Chat.Id;

    if (message.Type != MessageType.Text)
    {
        await bot.SendMessage(chatId, "Я розумію тільки текст. Картинки, файли, стікери та GIF не підтримуються.", cancellationToken: ct);
        return;
    }

    string messageText = (message.Text ?? "").Trim();

    if (messageText == "/start" || messageText == "Перезавантажити 🔄")
    {
        await bot.SendMessage(chatId, "Бот-перекладач готовий! 🇺🇦 ↔ 🇵🇱\nНадішліть текст українською — перекладу на польську. Надішліть польською — перекладу на українську.", replyMarkup: mainMenu, cancellationToken: ct);
        return;
    }

    if (messageText == "Інструкція ℹ️")
    {
        await bot.SendMessage(chatId, "Надішліть текст до 1000 знаків. Бот автоматично перекладе його з польської на українську або з української на польську.", cancellationToken: ct);
        return;
    }

    if (messageText.Length > 1000)
    {
        await bot.SendMessage(chatId, "Помилка: Текст занадто довгий (максимум 1000 знаків).", cancellationToken: ct);
        return;
    }

    if (messageText.Length < 2 && !char.IsLetterOrDigit(messageText[0]))
    {
        await bot.SendMessage(chatId, "Не вдалося розпізнати текст для перекладу. Спробуйте ще раз.", cancellationToken: ct);
        return;
    }

    try
    {
        await bot.SendChatAction(chatId, ChatAction.Typing, cancellationToken: ct);

        string translation = await openAiService.GetTranslation(messageText);

        await bot.SendMessage(chatId, translation, cancellationToken: ct);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Помилка: {ex.Message}");
        await bot.SendMessage(chatId, "Сервіс тимчасово недоступний. Спробуйте пізніше.", cancellationToken: ct);
    }
}

Task HandleErrorAsync(ITelegramBotClient bot, Exception ex, CancellationToken ct)
{
    Console.WriteLine($"Telegram Error: {ex.Message}");
    return Task.CompletedTask;
}

Console.WriteLine("Бот працює.");
botClient.StartReceiving(HandleUpdateAsync, HandleErrorAsync, new ReceiverOptions(), cts.Token);

Console.ReadLine();
cts.Cancel();