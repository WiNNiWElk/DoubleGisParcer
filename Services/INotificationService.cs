namespace DoubleGisParser.Services;

public interface INotificationService
{
    Task SendMessageAsync(string message);
}