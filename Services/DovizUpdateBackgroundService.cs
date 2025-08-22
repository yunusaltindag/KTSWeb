namespace KTSWeb.Services
{
	public class DovizUpdateBackgroundService : BackgroundService
	{
		private readonly IServiceProvider _serviceProvider;
		private readonly ILogger<DovizUpdateBackgroundService> _logger;

		public DovizUpdateBackgroundService(
			IServiceProvider serviceProvider,
			ILogger<DovizUpdateBackgroundService> logger)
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
					// Her gün saat 14:30'da güncelle (TCMB yayın saati)
					var now = DateTime.Now;
					var updateTime = new DateTime(now.Year, now.Month, now.Day, 14, 30, 0);

					if (now > updateTime)
						updateTime = updateTime.AddDays(1);

					var delay = updateTime - now;
					await Task.Delay(delay, stoppingToken);

					// Sadece hafta içi güncelle
					if (DateTime.Now.DayOfWeek != DayOfWeek.Saturday &&
						DateTime.Now.DayOfWeek != DayOfWeek.Sunday)
					{
						using var scope = _serviceProvider.CreateScope();
						var dovizService = scope.ServiceProvider.GetRequiredService<IDovizService>();

						var sonuc = await dovizService.UpdateDovizKurlariAsync();
						_logger.LogInformation($"Otomatik döviz güncelleme: {(sonuc ? "Başarılı" : "Başarısız")}");
					}
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Otomatik döviz güncelleme hatası");
				}

				// 24 saat bekle
				await Task.Delay(TimeSpan.FromHours(24), stoppingToken);
			}
		}
	}

}
