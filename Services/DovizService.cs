using Dapper;
using KTSWeb.Data;
using KTSWeb.Models.Entities;
using Microsoft.Data.Sqlite;
using System.Globalization;
using System.Xml;

namespace KTSWeb.Services
{
	public class DovizService : IDovizService
	{
		private readonly IRepository<DovizKuru> _dovizRepository;
		private readonly string _connectionString;
		private readonly ILogger<DovizService> _logger;
		private readonly HttpClient _httpClient;

		// TCMB XML URL'si
		private const string TCMB_URL = "https://www.tcmb.gov.tr/kurlar/today.xml";

		public DovizService(
			IRepository<DovizKuru> dovizRepository,
			string connectionString,
			ILogger<DovizService> logger,
			HttpClient httpClient)
		{
			_dovizRepository = dovizRepository;
			_connectionString = connectionString;
			_logger = logger;
			_httpClient = httpClient;
		}

		public async Task<bool> UpdateDovizKurlariAsync()
		{
			try
			{
				_logger.LogInformation("TCMB'den döviz kurları çekiliyor...");

				// TCMB XML'ini çek
				var xmlContent = await _httpClient.GetStringAsync(TCMB_URL);

				// XML'i parse et
				var xmlDoc = new XmlDocument();
				xmlDoc.LoadXml(xmlContent);

				// Tarih parsing'ini düzelt
				var tarihNode = xmlDoc.SelectSingleNode("//Tarih_Date");
				DateTime kurTarihi;

				if (tarihNode?.Attributes["Tarih"]?.Value != null)
				{
					var tarihString = tarihNode.Attributes["Tarih"].Value;
					_logger.LogInformation($"TCMB tarih string: {tarihString}");

					// Farklı tarih formatlarını dene
					if (!DateTime.TryParseExact(tarihString, "MM/dd/yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out kurTarihi))
					{
						if (!DateTime.TryParseExact(tarihString, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out kurTarihi))
						{
							if (!DateTime.TryParseExact(tarihString, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out kurTarihi))
							{
								if (!DateTime.TryParse(tarihString, out kurTarihi))
								{
									_logger.LogWarning($"Tarih parse edilemedi: {tarihString}, bugünkü tarihi kullanıyorum");
									kurTarihi = DateTime.Now.Date;
								}
							}
						}
					}
				}
				else
				{
					_logger.LogWarning("XML'de tarih bulunamadı, bugünkü tarihi kullanıyorum");
					kurTarihi = DateTime.Now.Date;
				}

				_logger.LogInformation($"Kullanılan kur tarihi: {kurTarihi:yyyy-MM-dd}");

				// Bugün için kur var mı kontrol et
				using var connection = new SqliteConnection(_connectionString);
				var mevcutKur = await connection.QueryFirstOrDefaultAsync<int>(
					"SELECT COUNT(*) FROM DovizKuru WHERE DATE(Tarih) = DATE(@tarih)",
					new { tarih = kurTarihi.ToString("yyyy-MM-dd") });

				if (mevcutKur > 0)
				{
					_logger.LogInformation("Bu tarih için kur zaten mevcut.");
					return true;
				}

				// İstediğimiz dövizler
				var istenenDovizler = new Dictionary<string, string>
		{
			{"USD", "US DOLLAR"},
			{"EUR", "EURO"},
			{"GBP", "POUND STERLING"}
		};

				var yeniKurlar = new List<DovizKuru>();

				foreach (var doviz in istenenDovizler)
				{
					try
					{
						var currencyNode = xmlDoc.SelectSingleNode($"//Currency[@Kod='{doviz.Key}']");

						if (currencyNode != null)
						{
							var unitNode = currencyNode.SelectSingleNode("Unit");
							var buyingNode = currencyNode.SelectSingleNode("ForexBuying");
							var sellingNode = currencyNode.SelectSingleNode("ForexSelling");

							if (buyingNode != null && sellingNode != null)
							{
								// Güvenli decimal parsing
								if (decimal.TryParse(unitNode?.InnerText ?? "1", NumberStyles.Any, CultureInfo.InvariantCulture, out decimal unit) &&
									decimal.TryParse(buyingNode.InnerText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal buyingRate) &&
									decimal.TryParse(sellingNode.InnerText, NumberStyles.Any, CultureInfo.InvariantCulture, out decimal sellingRate))
								{
									var buying = buyingRate / unit;
									var selling = sellingRate / unit;

									var yeniKur = new DovizKuru
									{
										DovizKodu = doviz.Key,
										DovizAdi = doviz.Value,
										AlisFiyati = buying,
										SatisFiyati = selling,
										Tarih = kurTarihi,
										Aktif = true
									};

									yeniKurlar.Add(yeniKur);
									_logger.LogInformation($"{doviz.Key}: Alış={buying:F4}, Satış={selling:F4}");
								}
								else
								{
									_logger.LogWarning($"{doviz.Key} için kur değerleri parse edilemedi");
								}
							}
							else
							{
								_logger.LogWarning($"{doviz.Key} için ForexBuying/ForexSelling node'ları bulunamadı");
							}
						}
						else
						{
							_logger.LogWarning($"{doviz.Key} dövizi XML'de bulunamadı");
						}
					}
					catch (Exception ex)
					{
						_logger.LogError(ex, $"{doviz.Key} dövizi işlenirken hata: {ex.Message}");
					}
				}

				// Hiç kur bulunamadıysa manuel kurları ekle (fallback)
				if (yeniKurlar.Count == 0)
				{
					_logger.LogWarning("TCMB'den kur alınamadı, manuel kurları ekliyorum");
					yeniKurlar.AddRange(GetFallbackRates(kurTarihi));
				}

				// Veritabanına kaydet
				foreach (var kur in yeniKurlar)
				{
					await _dovizRepository.InsertAsync(kur);
				}

				_logger.LogInformation($"{yeniKurlar.Count} adet döviz kuru güncellendi.");
				return true;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Döviz kurları güncellenirken hata oluştu: {ErrorMessage}", ex.Message);

				// Fallback: Manuel kurları ekle
				try
				{
					var fallbackKurlar = GetFallbackRates(DateTime.Now.Date);
					foreach (var kur in fallbackKurlar)
					{
						await _dovizRepository.InsertAsync(kur);
					}
					_logger.LogInformation("Fallback kurları eklendi.");
					return true;
				}
				catch (Exception fallbackEx)
				{
					_logger.LogError(fallbackEx, "Fallback kurları eklenirken hata oluştu");
					return false;
				}
			}
		}

		private List<DovizKuru> GetFallbackRates(DateTime tarih)
		{
			return new List<DovizKuru>
	{
		new DovizKuru
		{
			DovizKodu = "USD",
			DovizAdi = "US DOLLAR",
			AlisFiyati = 34.20m,
			SatisFiyati = 34.25m,
			Tarih = tarih,
			Aktif = true
		},
		new DovizKuru
		{
			DovizKodu = "EUR",
			DovizAdi = "EURO",
			AlisFiyati = 37.80m,
			SatisFiyati = 37.85m,
			Tarih = tarih,
			Aktif = true
		},
		new DovizKuru
		{
			DovizKodu = "GBP",
			DovizAdi = "POUND STERLING",
			AlisFiyati = 43.50m,
			SatisFiyati = 43.55m,
			Tarih = tarih,
			Aktif = true
		}
	};
		}


		public async Task<IEnumerable<DovizKuru>> GetGuncelKurlarAsync()
		{
			using var connection = new SqliteConnection(_connectionString);

			var kurlar = await connection.QueryAsync<DovizKuru>(@"
                SELECT * FROM DovizKuru 
                WHERE DATE(Tarih) = (SELECT MAX(DATE(Tarih)) FROM DovizKuru)
                  AND Aktif = 1
                ORDER BY DovizKodu");

			return kurlar;
		}

		public async Task<DovizKuru> GetKurByCodeAsync(string dovizKodu)
		{
			using var connection = new SqliteConnection(_connectionString);

			var kur = await connection.QueryFirstOrDefaultAsync<DovizKuru>(@"
                SELECT * FROM DovizKuru 
                WHERE DovizKodu = @dovizKodu 
                  AND DATE(Tarih) = (SELECT MAX(DATE(Tarih)) FROM DovizKuru WHERE DovizKodu = @dovizKodu)
                  AND Aktif = 1", new { dovizKodu });

			return kur;
		}

		public async Task<decimal> ConvertToTLAsync(decimal miktar, string dovizKodu)
		{
			if (dovizKodu == "TRY" || string.IsNullOrEmpty(dovizKodu))
				return miktar;

			var kur = await GetKurByCodeAsync(dovizKodu);
			return kur != null ? miktar * kur.SatisFiyati : miktar;
		}

		public async Task<decimal> ConvertFromTLAsync(decimal miktar, string dovizKodu)
		{
			if (dovizKodu == "TRY" || string.IsNullOrEmpty(dovizKodu))
				return miktar;

			var kur = await GetKurByCodeAsync(dovizKodu);
			return kur != null ? miktar / kur.AlisFiyati : miktar;
		}

		public async Task<decimal> GetKurAsync(string currencyCode)
		{
			// GetRateAsync ile aynı işlevi yapacak
			return await GetRateAsync(currencyCode);
		}

		public Task UpdateRatesAsync()
		{
			throw new NotImplementedException();
		}

		public Task<decimal> GetRateAsync(string currencyCode)
		{
			throw new NotImplementedException();
		}

		public Task<IEnumerable<DovizKuru>> GetAllRatesAsync()
		{
			throw new NotImplementedException();
		}
	}
}
