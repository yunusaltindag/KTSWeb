using KTSWeb.Models.Entities;

namespace KTSWeb.Services
{
	public interface IDepoService
	{
		Task<IEnumerable<Depo>> GetAllDepoAsync();
		Task<Depo> GetDepoByIdAsync(int id);
		Task<Depo> CreateDepoAsync(Depo depo);
		Task<bool> UpdateDepoAsync(Depo depo);
		Task<bool> DeleteDepoAsync(int id);
		Task<string> GenerateDepoKoduAsync();
		Task<bool> IsDepoKoduExistsAsync(string depoKodu, int? excludeId = null);
		Task<IEnumerable<StokDepo>> GetStokDepoListByDepoIdAsync(int depoId);
		Task<StokDepo> GetStokDepoAsync(int stokId, int depoId);
		Task<bool> UpdateStokDepoMiktarAsync(int stokId, int depoId, int miktar, string islemTipi);
		Task<Dictionary<int, int>> GetStokMiktarlarByDepoAsync(int depoId);
	}
}
