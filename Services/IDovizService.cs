using KTSWeb.Models.Entities;

namespace KTSWeb.Services
{
	public interface IDovizService
	{
		Task<bool> UpdateDovizKurlariAsync();
		Task<IEnumerable<DovizKuru>> GetGuncelKurlarAsync();
		Task<DovizKuru> GetKurByCodeAsync(string dovizKodu);
		Task<decimal> ConvertToTLAsync(decimal miktar, string dovizKodu);
		Task<decimal> ConvertFromTLAsync(decimal miktar, string dovizKodu);
		Task UpdateRatesAsync();
		Task<decimal> GetRateAsync(string currencyCode);
		Task<IEnumerable<DovizKuru>> GetAllRatesAsync();

		Task<decimal> GetKurAsync(string currencyCode);

	}

}
