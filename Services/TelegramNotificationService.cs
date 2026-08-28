using Telegram.Bot;
using Telegram.Bot.Types.Enums;

namespace DoubleGisParser.Services;

public class TelegramNotificationService : INotificationService
{
    private readonly ITelegramBotClient _botClient;
    private readonly List<long> _ownerIds;

    public TelegramNotificationService(ITelegramBotClient botClient, IConfiguration configuration)
    {
        _botClient = botClient;
        _ownerIds = configuration.GetSection("Telegram:OwnerChatIds").Get<List<long>>() ?? new List<long>();
    }

    public async Task SendMessageAsync(string message)
    {
        if (_ownerIds == null || _ownerIds.Count == 0) { return; }

        foreach (var chatId in _ownerIds)
        {
            try
            {
                await _botClient.SendMessage(chatId, message);
            }
            catch(Exception ex)
            {
                System.Console.WriteLine($"Не удалось отправить сообщение в чат {chatId}: {ex.Message}");
            }
        }
    }
}