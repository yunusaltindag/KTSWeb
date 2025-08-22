namespace KTSWeb.Services
{
	public class AjandaReminderBackgroundService : BackgroundService
	{
		private readonly IServiceProvider _serviceProvider;
		private readonly ILogger<AjandaReminderBackgroundService> _logger;

		public AjandaReminderBackgroundService(
			IServiceProvider serviceProvider,
			ILogger<AjandaReminderBackgroundService> logger)
		{
			_serviceProvider = serviceProvider;
			_logger = logger;
		}

		protected override async Task ExecuteAsync(CancellationToken stoppingToken)
		{
			while (!stoppingToken.IsCancellationRequested)
			{
				try
				{
					using var scope = _serviceProvider.CreateScope();
					var ajandaService = scope.ServiceProvider.GetRequiredService<IAjandaService>();

					await ajandaService.ProcessRemindersAsync();
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Ajanda hatırlatıcı servisi hatası");
				}

				// Her 5 dakikada bir kontrol et
				await Task.Delay(TimeSpan.FromMinutes(5), stoppingToken);
			}
		}
	}
}
