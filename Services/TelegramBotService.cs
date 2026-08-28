using System.Text;
using DoubleGisParser.Models;
using Microsoft.AspNetCore.Mvc.TagHelpers;
using Telegram.Bot;
using Telegram.Bot.Polling;
using Telegram.Bot.Types;
using Telegram.Bot.Types.Enums;

namespace DoubleGisParser.Services;

public class TelegramBotService
{
    private readonly ITelegramBotClient _botClient;
    private readonly IDoubleGisService _doubleGisService;
    private readonly INotificationService _notificationService;
    private readonly ILogger<TelegramBotService> _logger;
    private readonly CancellationTokenSource _cts;

    public TelegramBotService(
        ITelegramBotClient telegramBotClient,
        IDoubleGisService doubleGisService,
        INotificationService notificationService,
        ILogger<TelegramBotService> logger
    )
    {
        _botClient = telegramBotClient;
        _doubleGisService = doubleGisService;
        _notificationService = notificationService;
        _logger = logger;
        _cts = new CancellationTokenSource();
    }

    public async Task StartAsync()
    {
        var recieverOptions = new ReceiverOptions { AllowedUpdates = new[] { UpdateType.Message } };

        _botClient.StartReceiving(
            updateHandler: HandleUpdateAsync,
            errorHandler: HandleErrorAsync,
            recieverOptions,
            _cts.Token
        );

        _logger.LogInformation("Телеграмм-бот запущен!");
        await Task.Delay(-1, _cts.Token);
    }

    public void Stop()
    {
        _cts.Cancel();
        _logger.LogInformation("Телеграмм-бот остановлен");
    }

    private async Task HandleUpdateAsync(
        ITelegramBotClient botClient,
        Update update,
        CancellationToken cancellationToken
    )
    {
        if (update.Message is not { } message || string.IsNullOrEmpty(message.Text))
        {
            return;
        }

        var chatId = message.Chat.Id;
        var text = message.Text.Trim();

        if (text.StartsWith("/start"))
        {
            await botClient.SendMessage(
                chatId,
                "Double Gis Parcer\n\n"
                    + "Команды:\n"
                    + "/parse <запрос> <regionId> — запустить парсинг\n"
                    + "/help — помощь"
            );
        }
        else if (text.StartsWith("/parse"))
        {
            var parts = text.Split(" ", StringSplitOptions.RemoveEmptyEntries);

            if (parts.Length < 3)
            {
                await botClient.SendMessage(chatId, "Формат: /parse <запрос> <regionId>");
                return;
            }

            var query = parts[1];

            if (!Int32.TryParse(parts[2], out var regionId))
            {
                await botClient.SendMessage(chatId, "Формат: /parse <запрос> <regionId>");
                return;
            }

            await botClient.SendMessage(chatId, $"Парсинг: запрос - {query}, регион - {regionId}");

            try
            {
                var result = await _doubleGisService.ParseAndSaveAsync(query, regionId);
                var resultMessage = FormatOrganizationsMessage(result.SavedCount, result.SavedOrganizations);
                await botClient.SendMessage(chatId, resultMessage, parseMode: ParseMode.Markdown);
            }
            catch (Exception ex)
            {
                _logger.LogError("Ошибка при парсинге", ex);
                botClient.SendMessage(chatId, $"Ошибка: {ex.Message}");
            }
        }
        else if (text.StartsWith("/help"))
        {
            await botClient.SendMessage(
                chatId,
                "Доступные команды:\n"
                    + "/start — приветствие\n"
                    + "/parse <запрос> <regionId> — запустить парсинг\n"
                    + "/help — помощь"
            );
        }
        else
        {
            await botClient.SendMessage(chatId, "Хуй пойми что за команда, юз /help");
        }
    }

    private string FormatOrganizationsMessage(int totalSaved, List<Organization> organizations)
    {
        if (organizations == null || organizations.Count == 0)
        {
            return "Нет резултатов парсинга";
        }

        var sb = new StringBuilder();
        sb.AppendLine($"**Сохранено заведений:** {totalSaved}");
        sb.AppendLine();

        var counter = 1;

        foreach(var organization in organizations)
        {
            sb.AppendLine($"{counter}. **{organization.Name}**");
            sb.AppendLine($"   📍 {organization.Address ?? "Адрес не указан"}");
            sb.AppendLine($"   🔗 {organization.Url}");
            sb.AppendLine($"   📅 {organization.CreatedAt:dd.MM.yyyy}");
            sb.AppendLine("   ----------");
            counter++;
        }

        return sb.ToString();
    }

    private Task HandleErrorAsync(ITelegramBotClient botClient, Exception exception, CancellationToken cancellationToken)
    {
        _logger.LogError(exception, "Ошибка в боте");
        return Task.CompletedTask;
    }   
}
