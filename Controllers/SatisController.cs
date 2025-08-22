using Dapper;
using KTSWeb.Data;
using KTSWeb.Models.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;

namespace KTSWeb.Controllers
{
	public class SatisController : Controller
	{
		private readonly IRepository<Satis> _satisRepository;
		private readonly IRepository<SatisDetay> _satisDetayRepository;
		private readonly IRepository<Stok> _stokRepository;
		private readonly IRepository<Cari> _cariRepository;
		private readonly string _connectionString;

		public SatisController(
			IRepository<Satis> satisRepository,
			IRepository<SatisDetay> satisDetayRepository,
			IRepository<Stok> stokRepository,
			IRepository<Cari> cariRepository,
			string connectionString)
		{
			_satisRepository = satisRepository;
			_satisDetayRepository = satisDetayRepository;
			_stokRepository = stokRepository;
			_cariRepository = cariRepository;
			_connectionString = connectionString;
		}

		public async Task<IActionResult> Index()
		{
			using var connection = new SqliteConnection(_connectionString);
			var sql = @"
                SELECT s.*, c.CariAdi 
                FROM Satis s 
                LEFT JOIN Cari c ON s.CariId = c.Id 
                ORDER BY s.SatisTarihi DESC";

			var satislar = await connection.QueryAsync(sql);
			return View(satislar);
		}

		public async Task<IActionResult> Perakende()
		{
			ViewBag.Stoklar = await _stokRepository.GetAllAsync();
			return View();
		}

		[HttpPost]
		public async Task<IActionResult> PerakendeSatis([FromBody] PerakendeSatisModel model)
		{
			try
			{
				using var connection = new SqliteConnection(_connectionString);
				using var transaction = connection.BeginTransaction();

				// Satış kaydı oluştur
				var satisNo = GenerateSatisNo();
				var satis = new Satis
				{
					SatisNo = satisNo,
					SatisTarihi = DateTime.Now,
					SatisTipi = "Perakende",
					AraToplam = model.AraToplam,
					KdvToplami = model.KdvToplami,
					GenelToplam = model.GenelToplam,
					OdenenTutar = model.OdenenTutar,
					KalanTutar = model.GenelToplam - model.OdenenTutar,
					OdemeTipi = model.OdemeTipi
				};

				var satisId = await _satisRepository.InsertAsync(satis);

				// Satış detaylarını kaydet
				foreach (var item in model.Urunler)
				{
					var satisDetay = new SatisDetay
					{
						SatisId = satisId,
						StokId = item.StokId,
						Miktar = item.Miktar,
						BirimFiyat = item.BirimFiyat,
						KdvOrani = item.KdvOrani,
						Tutar = item.Tutar,
						KdvTutari = item.KdvTutari,
						ToplamTutar = item.ToplamTutar
					};

					await _satisDetayRepository.InsertAsync(satisDetay);

					// Stok güncelle
					var stok = await _stokRepository.GetByIdAsync(item.StokId);
					if (stok != null)
					{
						stok.MevcutMiktar -= item.Miktar;
						await _stokRepository.UpdateAsync(stok);
					}
				}

				transaction.Commit();

				return Json(new { success = true, satisNo = satisNo });
			}
			catch (Exception ex)
			{
				return Json(new { success = false, message = ex.Message });
			}
		}

		[HttpGet]
		public async Task<IActionResult> GetStokByBarkod(string barkod)
		{
			using var connection = new SqliteConnection(_connectionString);
			var stok = await connection.QueryFirstOrDefaultAsync<Stok>(
				"SELECT * FROM Stok WHERE Barkod = @Barkod AND Aktif = 1",
				new { Barkod = barkod });

			if (stok != null)
			{
				return Json(new
				{
					success = true,
					stok = new
					{
						stok.Id,
						stok.StokKodu,
						stok.StokAdi,
						stok.SatisFiyati,
						stok.KdvOrani,
						stok.MevcutMiktar,
						stok.Birimi
					}
				});
			}

			return Json(new { success = false, message = "Ürün bulunamadı!" });
		}


		// SatisController.cs dosyasına eklenecek metodlar

		[HttpGet]
		public async Task<IActionResult> GetRecentSales(int count = 5)
		{
			try
			{
				using var connection = new SqliteConnection(_connectionString);

				var recentSales = await connection.QueryAsync(@"
            SELECT 
                s.Id,
                s.SatisNo,
                s.SatisTarihi,
                s.GenelToplam,
                c.CariAdi,
                s.OdemeTipi
            FROM Satis s 
            LEFT JOIN Cari c ON s.CariId = c.Id 
            ORDER BY s.SatisTarihi DESC, s.Id DESC
            LIMIT @count", new { count });

				return Json(recentSales);
			}
			catch (Exception ex)
			{
				//_logger?.LogError(ex, "Son satışlar alınırken hata oluştu");
				return Json(new List<object>());
			}
		}

		[HttpGet]
		public async Task<IActionResult> Details(int id)
		{
			try
			{
				using var connection = new SqliteConnection(_connectionString);

				// Satış bilgisi
				var satis = await connection.QueryFirstOrDefaultAsync(@"
            SELECT 
                s.*,
                c.CariAdi,
                c.CariKodu,
                c.Telefon as CariTelefon
            FROM Satis s 
            LEFT JOIN Cari c ON s.CariId = c.Id 
            WHERE s.Id = @id", new { id });

				if (satis == null)
					return NotFound();

				// Satış detayları
				var detaylar = await connection.QueryAsync(@"
            SELECT 
                sd.*,
                st.StokAdi,
                st.StokKodu,
                st.Birimi
            FROM SatisDetay sd
            INNER JOIN Stok st ON sd.StokId = st.Id
            WHERE sd.SatisId = @id
            ORDER BY sd.Id", new { id });

				ViewBag.SatisDetaylari = detaylar;
				return View(satis);
			}
			catch (Exception ex)
			{
				//_logger?.LogError(ex, "Satış detayı alınırken hata oluştu");
				return NotFound();
			}
		}


		private string GenerateSatisNo()
		{
			return "SAT" + DateTime.Now.ToString("yyyyMMddHHmmss");
		}
	}

	public class PerakendeSatisModel
	{
		public List<SatisUrunModel> Urunler { get; set; } = new();
		public decimal AraToplam { get; set; }
		public decimal KdvToplami { get; set; }
		public decimal GenelToplam { get; set; }
		public decimal OdenenTutar { get; set; }
		public string OdemeTipi { get; set; }
	}

	public class SatisUrunModel
	{
		public int StokId { get; set; }
		public int Miktar { get; set; }
		public decimal BirimFiyat { get; set; }
		public decimal KdvOrani { get; set; }
		public decimal Tutar { get; set; }
		public decimal KdvTutari { get; set; }
		public decimal ToplamTutar { get; set; }
	}

}
