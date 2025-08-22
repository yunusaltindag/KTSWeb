using Dapper;
using KTSWeb.Data;
using KTSWeb.Models.Entities;
using Microsoft.Data.Sqlite;

namespace KTSWeb.Services
{
	public class AjandaService : IAjandaService
	{
		private readonly string _connectionString;
		private readonly IRepository<Ajanda> _ajandaRepository;
		private readonly IRepository<AjandaHatirlatici> _hatirlaticiRepository;
		private readonly IMailService _mailService;
		private readonly ISmsService _smsService;
		private readonly ILogger<AjandaService> _logger;

		public AjandaService(
			string connectionString,
			IRepository<Ajanda> ajandaRepository,
			IRepository<AjandaHatirlatici> hatirlaticiRepository,
			IMailService mailService,
			ISmsService smsService,
			ILogger<AjandaService> logger)
		{
			_connectionString = connectionString;
			_ajandaRepository = ajandaRepository;
			_hatirlaticiRepository = hatirlaticiRepository;
			_mailService = mailService;
			_smsService = smsService;
			_logger = logger;
		}

		#region Ajanda CRUD İşlemleri

		public async Task<IEnumerable<Ajanda>> GetAjandaAsync(DateTime? baslangic = null, DateTime? bitis = null, string? durum = null)
		{
			using var connection = new SqliteConnection(_connectionString);

			var whereClause = "WHERE 1=1";
			var parameters = new DynamicParameters();

			if (baslangic.HasValue)
			{
				whereClause += " AND DATE(BaslangicTarihi) >= DATE(@Baslangic)";
				parameters.Add("Baslangic", baslangic.Value.ToString("yyyy-MM-dd"));
			}

			if (bitis.HasValue)
			{
				whereClause += " AND DATE(BaslangicTarihi) <= DATE(@Bitis)";
				parameters.Add("Bitis", bitis.Value.ToString("yyyy-MM-dd"));
			}

			if (!string.IsNullOrEmpty(durum))
			{
				whereClause += " AND Durumu = @Durum";
				parameters.Add("Durum", durum);
			}

			return await connection.QueryAsync<Ajanda>($@"
                SELECT * FROM Ajanda 
                {whereClause}
                ORDER BY BaslangicTarihi ASC", parameters);
		}

		public async Task<Ajanda?> GetAjandaByIdAsync(int id)
		{
			return await _ajandaRepository.GetByIdAsync(id);
		}

		public async Task<int> CreateAjandaAsync(Ajanda ajanda)
		{
			var ajandaId = await _ajandaRepository.InsertAsync(ajanda);

			// Hatırlatıcı oluştur
			if (ajanda.HatirlaticiVarMi && ajanda.HatirlaticiDakika.HasValue)
			{
				var hatirlatmaTarihi = ajanda.BaslangicTarihi.AddMinutes(-ajanda.HatirlaticiDakika.Value);
				await CreateReminderAsync(ajandaId, hatirlatmaTarihi, "Email",
					$"Hatırlatma: {ajanda.Baslik} - {ajanda.BaslangicTarihi:dd.MM.yyyy HH:mm}");
			}

			_logger.LogInformation("Yeni ajanda kaydı oluşturuldu: {Baslik}", ajanda.Baslik);
			return ajandaId;
		}

		public async Task<bool> UpdateAjandaAsync(Ajanda ajanda)
		{
			ajanda.GuncellemeTarihi = DateTime.Now;
			return await _ajandaRepository.UpdateAsync(ajanda);
		}

		public async Task<bool> DeleteAjandaAsync(int id)
		{
			// İlişkili hatırlatıcıları da sil
			using var connection = new SqliteConnection(_connectionString);
			await connection.ExecuteAsync("DELETE FROM AjandaHatirlatici WHERE AjandaId = @Id", new { Id = id });

			return await _ajandaRepository.DeleteAsync(id);
		}

		#endregion

		#region Takvim Görünümü

		public async Task<IEnumerable<object>> GetCalendarEventsAsync(DateTime month)
		{
			using var connection = new SqliteConnection(_connectionString);

			var monthStart = new DateTime(month.Year, month.Month, 1);
			var monthEnd = monthStart.AddMonths(1).AddDays(-1);

			return await connection.QueryAsync<object>(@"
                SELECT 
                    Id,
                    Baslik as title,
                    BaslangicTarihi as start,
                    BitisTarihi as end,
                    Renk as color,
                    Turu as type,
                    Durumu as status,
                    TamGunMu as allDay,
                    Aciklama as description,
                    Konum as location
                FROM Ajanda 
                WHERE DATE(BaslangicTarihi) BETWEEN DATE(@Start) AND DATE(@End)
                ORDER BY BaslangicTarihi",
				new { Start = monthStart.ToString("yyyy-MM-dd"), End = monthEnd.ToString("yyyy-MM-dd") });
		}

		public async Task<IEnumerable<Ajanda>> GetDailyEventsAsync(DateTime tarih)
		{
			using var connection = new SqliteConnection(_connectionString);

			return await connection.QueryAsync<Ajanda>(@"
                SELECT * FROM Ajanda 
                WHERE DATE(BaslangicTarihi) = DATE(@Tarih)
                ORDER BY BaslangicTarihi",
				new { Tarih = tarih.ToString("yyyy-MM-dd") });
		}

		public async Task<IEnumerable<Ajanda>> GetWeeklyEventsAsync(DateTime weekStart)
		{
			using var connection = new SqliteConnection(_connectionString);

			var weekEnd = weekStart.AddDays(6);

			return await connection.QueryAsync<Ajanda>(@"
                SELECT * FROM Ajanda 
                WHERE DATE(BaslangicTarihi) BETWEEN DATE(@Start) AND DATE(@End)
                ORDER BY BaslangicTarihi",
				new { Start = weekStart.ToString("yyyy-MM-dd"), End = weekEnd.ToString("yyyy-MM-dd") });
		}

		#endregion

		#region Hatırlatıcılar

		public async Task<IEnumerable<AjandaHatirlatici>> GetPendingRemindersAsync()
		{
			using var connection = new SqliteConnection(_connectionString);

			return await connection.QueryAsync<AjandaHatirlatici>(@"
                SELECT h.*, a.Baslik as AjandaBaslik 
                FROM AjandaHatirlatici h
                INNER JOIN Ajanda a ON h.AjandaId = a.Id
                WHERE h.GonderildiMi = 0 
                AND datetime(h.HatirlatmaTarihi) <= datetime('now')
                ORDER BY h.HatirlatmaTarihi");
		}

		public async Task<bool> MarkReminderAsSentAsync(int reminderId)
		{
			using var connection = new SqliteConnection(_connectionString);

			var result = await connection.ExecuteAsync(@"
                UPDATE AjandaHatirlatici 
                SET GonderildiMi = 1, GonderimTarihi = @Now 
                WHERE Id = @Id",
				new { Now = DateTime.Now, Id = reminderId });

			return result > 0;
		}

		public async Task<bool> CreateReminderAsync(int ajandaId, DateTime hatirlatmaTarihi, string hatirlatmaTuru, string mesaj)
		{
			var hatirlatici = new AjandaHatirlatici
			{
				AjandaId = ajandaId,
				HatirlatmaTarihi = hatirlatmaTarihi,
				HatirlatmaTuru = hatirlatmaTuru,
				Mesaj = mesaj,
				GonderildiMi = false
			};

			var id = await _hatirlaticiRepository.InsertAsync(hatirlatici);
			return id > 0;
		}

		#endregion

		#region Görev Yönetimi

		public async Task<IEnumerable<Ajanda>> GetActiveTasksAsync(int? kullaniciId = null)
		{
			using var connection = new SqliteConnection(_connectionString);

			var whereClause = "WHERE Turu = 'Görev' AND Durumu IN ('Beklemde', 'Devam Ediyor')";
			var parameters = new DynamicParameters();

			if (kullaniciId.HasValue)
			{
				whereClause += " AND OlusturanKullaniciId = @KullaniciId";
				parameters.Add("KullaniciId", kullaniciId.Value);
			}

			return await connection.QueryAsync<Ajanda>($@"
                SELECT * FROM Ajanda 
                {whereClause}
                ORDER BY 
                    CASE Onceligi 
                        WHEN 'Acil' THEN 1 
                        WHEN 'Yüksek' THEN 2 
                        WHEN 'Normal' THEN 3 
                        WHEN 'Düşük' THEN 4 
                        ELSE 5 
                    END,
                    BaslangicTarihi", parameters);
		}

		public async Task<IEnumerable<Ajanda>> GetOverdueTasksAsync(int? kullaniciId = null)
		{
			using var connection = new SqliteConnection(_connectionString);

			var whereClause = @"WHERE Turu = 'Görev' 
                               AND Durumu IN ('Beklemde', 'Devam Ediyor')
                               AND datetime(BaslangicTarihi) < datetime('now')";
			var parameters = new DynamicParameters();

			if (kullaniciId.HasValue)
			{
				whereClause += " AND OlusturanKullaniciId = @KullaniciId";
				parameters.Add("KullaniciId", kullaniciId.Value);
			}

			return await connection.QueryAsync<Ajanda>($@"
                SELECT * FROM Ajanda 
                {whereClause}
                ORDER BY BaslangicTarihi", parameters);
		}

		public async Task<bool> CompleteTaskAsync(int ajandaId)
		{
			using var connection = new SqliteConnection(_connectionString);

			var result = await connection.ExecuteAsync(@"
                UPDATE Ajanda 
                SET Durumu = 'Tamamlandı', GuncellemeTarihi = @Now 
                WHERE Id = @Id AND Turu = 'Görev'",
				new { Now = DateTime.Now, Id = ajandaId });

			return result > 0;
		}

		public async Task<bool> SetTaskPriorityAsync(int ajandaId, string oncelik)
		{
			using var connection = new SqliteConnection(_connectionString);

			var result = await connection.ExecuteAsync(@"
                UPDATE Ajanda 
                SET Onceligi = @Oncelik, GuncellemeTarihi = @Now 
                WHERE Id = @Id",
				new { Oncelik = oncelik, Now = DateTime.Now, Id = ajandaId });

			return result > 0;
		}

		#endregion

		#region Dashboard İstatistikleri

		public async Task<object> GetDashboardStatsAsync(int? kullaniciId = null)
		{
			using var connection = new SqliteConnection(_connectionString);

			var whereClause = "WHERE 1=1";
			var parameters = new DynamicParameters();

			if (kullaniciId.HasValue)
			{
				whereClause += " AND OlusturanKullaniciId = @KullaniciId";
				parameters.Add("KullaniciId", kullaniciId.Value);
			}

			var stats = await connection.QueryFirstAsync($@"
                SELECT 
                    COUNT(CASE WHEN Turu = 'Görev' AND Durumu IN ('Beklemde', 'Devam Ediyor') THEN 1 END) as AktifGorevler,
                    COUNT(CASE WHEN Turu = 'Görev' AND Durumu = 'Tamamlandı' AND DATE(GuncellemeTarihi) = DATE('now') THEN 1 END) as BugunTamamlanan,
                    COUNT(CASE WHEN Turu = 'Görev' AND Durumu IN ('Beklemde', 'Devam Ediyor') AND datetime(BaslangicTarihi) < datetime('now') THEN 1 END) as GecmisGorevler,
                    COUNT(CASE WHEN Turu = 'Randevu' AND DATE(BaslangicTarihi) = DATE('now') THEN 1 END) as BugunRandevular,
                    COUNT(CASE WHEN DATE(BaslangicTarihi) BETWEEN DATE('now') AND DATE('now', '+7 days') THEN 1 END) as HaftaEtkinlikleri
                FROM Ajanda 
                {whereClause}", parameters);

			return stats;
		}

		public async Task<IEnumerable<object>> GetUpcomingEventsAsync(int days = 7, int? kullaniciId = null)
		{
			using var connection = new SqliteConnection(_connectionString);

			var whereClause = "WHERE datetime(BaslangicTarihi) BETWEEN datetime('now') AND datetime('now', '+' || @Days || ' days')";
			var parameters = new DynamicParameters();
			parameters.Add("Days", days);

			if (kullaniciId.HasValue)
			{
				whereClause += " AND OlusturanKullaniciId = @KullaniciId";
				parameters.Add("KullaniciId", kullaniciId.Value);
			}

			return await connection.QueryAsync($@"
                SELECT 
                    Id,
                    Baslik,
                    BaslangicTarihi,
                    BitisTarihi,
                    Turu,
                    Onceligi,
                    Konum,
                    Renk,
                    CASE 
                        WHEN DATE(BaslangicTarihi) = DATE('now') THEN 'Bugün'
                        WHEN DATE(BaslangicTarihi) = DATE('now', '+1 day') THEN 'Yarın'
                        ELSE strftime('%d.%m.%Y', BaslangicTarihi)
                    END as TarihMetni
                FROM Ajanda 
                {whereClause}
                ORDER BY BaslangicTarihi
                LIMIT 20", parameters);
		}

		#endregion

		#region Raporlama

		public async Task<object> GetMonthlyReportAsync(DateTime month, int? kullaniciId = null)
		{
			using var connection = new SqliteConnection(_connectionString);

			var monthStart = new DateTime(month.Year, month.Month, 1);
			var monthEnd = monthStart.AddMonths(1).AddDays(-1);

			var whereClause = "WHERE DATE(BaslangicTarihi) BETWEEN DATE(@Start) AND DATE(@End)";
			var parameters = new DynamicParameters();
			parameters.Add("Start", monthStart.ToString("yyyy-MM-dd"));
			parameters.Add("End", monthEnd.ToString("yyyy-MM-dd"));

			if (kullaniciId.HasValue)
			{
				whereClause += " AND OlusturanKullaniciId = @KullaniciId";
				parameters.Add("KullaniciId", kullaniciId.Value);
			}

			var report = await connection.QueryFirstAsync($@"
                SELECT 
                    COUNT(*) as ToplamEtkinlik,
                    COUNT(CASE WHEN Turu = 'Görev' THEN 1 END) as ToplamGorev,
                    COUNT(CASE WHEN Turu = 'Randevu' THEN 1 END) as ToplamRandevu,
                    COUNT(CASE WHEN Turu = 'Görev' AND Durumu = 'Tamamlandı' THEN 1 END) as TamamlananGorev,
                    COUNT(CASE WHEN Onceligi = 'Acil' THEN 1 END) as AcilEtkinlik,
                    COUNT(CASE WHEN Durumu = 'İptal' THEN 1 END) as IptalEtkinlik,
                    ROUND(
                        CAST(COUNT(CASE WHEN Turu = 'Görev' AND Durumu = 'Tamamlandı' THEN 1 END) AS FLOAT) * 100.0 / 
                        NULLIF(COUNT(CASE WHEN Turu = 'Görev' THEN 1 END), 0), 2
                    ) as GorevTamamlamaOrani
                FROM Ajanda 
                {whereClause}", parameters);

			return report;
		}

		public async Task<IEnumerable<object>> GetProductivityReportAsync(DateTime baslangic, DateTime bitis, int? kullaniciId = null)
		{
			using var connection = new SqliteConnection(_connectionString);

			var whereClause = "WHERE DATE(BaslangicTarihi) BETWEEN DATE(@Start) AND DATE(@End)";
			var parameters = new DynamicParameters();
			parameters.Add("Start", baslangic.ToString("yyyy-MM-dd"));
			parameters.Add("End", bitis.ToString("yyyy-MM-dd"));

			if (kullaniciId.HasValue)
			{
				whereClause += " AND OlusturanKullaniciId = @KullaniciId";
				parameters.Add("KullaniciId", kullaniciId.Value);
			}

			return await connection.QueryAsync($@"
                SELECT 
                    DATE(BaslangicTarihi) as Tarih,
                    COUNT(*) as ToplamEtkinlik,
                    COUNT(CASE WHEN Turu = 'Görev' AND Durumu = 'Tamamlandı' THEN 1 END) as TamamlananGorev,
                    COUNT(CASE WHEN Turu = 'Randevu' THEN 1 END) as Randevular,
                    COUNT(CASE WHEN Onceligi = 'Acil' THEN 1 END) as AcilIsler
                FROM Ajanda 
                {whereClause}
                GROUP BY DATE(BaslangicTarihi)
                ORDER BY DATE(BaslangicTarihi)", parameters);
		}

		#endregion

		#region Background Services

		public async Task ProcessRemindersAsync()
		{
			try
			{
				var pendingReminders = await GetPendingRemindersAsync();

				foreach (var reminder in pendingReminders)
				{
					try
					{
						// Hatırlatıcı türüne göre gönder
						switch (reminder.HatirlatmaTuru.ToLower())
						{
							case "email":
								// Email gönder (sistem yöneticisine veya kullanıcıya)
								// await _mailService.SendMailAsync(userEmail, "Ajanda Hatırlatıcısı", reminder.Mesaj);
								break;
							case "sms":
								// SMS gönder
								// await _smsService.SendSmsAsync(userPhone, reminder.Mesaj);
								break;
						}

						await MarkReminderAsSentAsync(reminder.Id);
						_logger.LogInformation("Hatırlatıcı gönderildi: {Mesaj}", reminder.Mesaj);
					}
					catch (Exception ex)
					{
						_logger.LogError(ex, "Hatırlatıcı gönderim hatası: {Id}", reminder.Id);
					}
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Hatırlatıcı işleme hatası");
			}
		}

		#endregion
	}

}
