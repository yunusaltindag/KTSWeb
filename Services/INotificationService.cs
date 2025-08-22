using System.Net.Mail;

namespace KTSWeb.Services
{
	public interface INotificationService
	{
		Task SendEmailAsync(EmailMessage message);
		Task SendSmsAsync(SmsMessage message);
		Task SendBulkAsync(List<NotificationRequest> requests);
	}

}
