using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;

namespace KTSWeb.Services
{
	public interface IAyarService
	{
		Task<string> GetAyarAsync(string anahtar);
		Task<T> GetAyarAsync<T>(string anahtar, T varsayilan = default(T));
		Task SetAyarAsync(string anahtar, string deger, string kategori = "Genel", string aciklama = "");
		Task<AyarlarViewModel> GetAyarlarViewModelAsync();
		Task SaveAyarlarAsync(AyarlarViewModel model);
		Task<IEnumerable<Ayar>> GetKategoriyeGoreAyarlarAsync(string kategori);
		Task<bool> LoadDefaultSettingsAsync();
	}
}
