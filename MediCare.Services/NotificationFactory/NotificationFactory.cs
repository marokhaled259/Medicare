using MediCare.Data.Enums;

namespace MediCare.Services.NotificationFactory;

public interface INotificationFactory
{
    INotificationSender Create(NotificationChannel channel);
}

public class NotificationFactory(IEnumerable<INotificationSender> senders) : INotificationFactory
{
    public INotificationSender Create(NotificationChannel channel) =>
        senders.FirstOrDefault(s => s.Channel == channel)
        ?? throw new NotSupportedException($"No sender registered for channel {channel}.");
}
