using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;

namespace KTSWeb.Services
{
	public interface IKasaService
	{
		// Kasa Tanım İşlemleri
		Task<IEnumerable<KasaTanim>> GetAktifKasalarAsync();
		Task<KasaTanim?> GetKasaByIdAsync(int kasaId);
		Task<int> CreateKasaAsync(KasaTanim kasa);
		Task<bool> UpdateKasaAsync(KasaTanim kasa);
		Task<bool> DeleteKasaAsync(int kasaId);

		// Kasa Hareket İşlemleri
		Task<int> AddKasaHareketiAsync(KasaHareketi hareket);
		Task<bool> UpdateKasaHareketiAsync(KasaHareketi hareket);
		Task<bool> DeleteKasaHareketiAsync(int hareketId);

		// Transfer İşlemleri
		Task<bool> KasaTransferAsync(KasaTransferViewModel transfer);

		// Bakiye İşlemleri
		Task<decimal> GetKasaBakiyeAsync(int kasaId);
		Task<IEnumerable<KasaBakiyeOzet>> GetTumKasaBakiyeleriAsync();
		Task<bool> UpdateKasaBakiyeAsync(int kasaId, decimal yeniTutar, string islemTipi);

		// Raporlama
		Task<IEnumerable<KasaHareketi>> GetKasaHareketleriAsync(int kasaId, DateTime? baslangic = null, DateTime? bitis = null);
		Task<object> GetKasaOzetAsync(int kasaId, DateTime tarih);

		// Para Birimi İşlemleri
		Task<IEnumerable<ParaBirimi>> GetParaBirimleriAsync();
		Task<decimal> ConvertCurrencyAsync(decimal tutar, string kaynakPB, string hedefPB);
	}

}
