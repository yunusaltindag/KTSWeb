using Dapper;
using KTSWeb.Data;
using KTSWeb.Exceptions;
using KTSWeb.Models.Entities;
using Microsoft.Data.Sqlite;

namespace KTSWeb.Services
{
	public interface IAjandaService
	{
		// Ajanda CRUD İşlemleri
		Task<IEnumerable<Ajanda>> GetAjandaAsync(DateTime? baslangic = null, DateTime? bitis = null, string? durum = null);
		Task<Ajanda?> GetAjandaByIdAsync(int id);
		Task<int> CreateAjandaAsync(Ajanda ajanda);
		Task<bool> UpdateAjandaAsync(Ajanda ajanda);
		Task<bool> DeleteAjandaAsync(int id);

		// Takvim Görünümü
		Task<IEnumerable<object>> GetCalendarEventsAsync(DateTime month);
		Task<IEnumerable<Ajanda>> GetDailyEventsAsync(DateTime tarih);
		Task<IEnumerable<Ajanda>> GetWeeklyEventsAsync(DateTime weekStart);

		// Hatırlatıcılar
		Task<IEnumerable<AjandaHatirlatici>> GetPendingRemindersAsync();
		Task<bool> MarkReminderAsSentAsync(int reminderId);
		Task<bool> CreateReminderAsync(int ajandaId, DateTime hatirlatmaTarihi, string hatirlatmaTuru, string mesaj);

		// Görev Yönetimi
		Task<IEnumerable<Ajanda>> GetActiveTasksAsync(int? kullaniciId = null);
		Task<IEnumerable<Ajanda>> GetOverdueTasksAsync(int? kullaniciId = null);
		Task<bool> CompleteTaskAsync(int ajandaId);
		Task<bool> SetTaskPriorityAsync(int ajandaId, string oncelik);

		// Dashboard İstatistikleri
		Task<object> GetDashboardStatsAsync(int? kullaniciId = null);
		Task<IEnumerable<object>> GetUpcomingEventsAsync(int days = 7, int? kullaniciId = null);

		// Raporlama
		Task<object> GetMonthlyReportAsync(DateTime month, int? kullaniciId = null);
		Task<IEnumerable<object>> GetProductivityReportAsync(DateTime baslangic, DateTime bitis, int? kullaniciId = null);
		Task ProcessRemindersAsync();
	}


	// Background Service for Reminders
	
}