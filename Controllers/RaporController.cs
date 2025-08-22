using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Dapper;

namespace KTSWeb.Controllers
{
	public class RaporController : Controller
	{
		private readonly string _connectionString;

		public RaporController(string connectionString)
		{
			_connectionString = connectionString;
		}

		public IActionResult Index()
		{
			return View();
		}

		public async Task<IActionResult> SatisRaporu(DateTime? baslangic, DateTime? bitis)
		{
			using var connection = new SqliteConnection(_connectionString);

			var sql = @"
                SELECT 
                    s.SatisNo,
                    s.SatisTarihi,
                    c.CariAdi,
                    s.SatisTipi,
                    s.GenelToplam,
                    s.OdemeTipi
                FROM Satis s
                LEFT JOIN Cari c ON s.CariId = c.Id
                WHERE (@baslangic IS NULL OR DATE(s.SatisTarihi) >= DATE(@baslangic))
                  AND (@bitis IS NULL OR DATE(s.SatisTarihi) <= DATE(@bitis))
                ORDER BY s.SatisTarihi DESC";

			var satislar = await connection.QueryAsync(sql, new { baslangic, bitis });

			ViewBag.Baslangic = baslangic;
			ViewBag.Bitis = bitis;
			ViewBag.ToplamSatis = satislar.Sum(s => (decimal)s.GenelToplam);
			ViewBag.SatisAdedi = satislar.Count();

			return View(satislar);
		}

		public async Task<IActionResult> StokRaporu()
		{
			using var connection = new SqliteConnection(_connectionString);

			var sql = @"
                SELECT 
                    StokKodu,
                    StokAdi,
                    MevcutMiktar,
                    MinimumStok,
                    SatisFiyati,
                    (MevcutMiktar * SatisFiyati) AS StokDegeri,
                    CASE 
                        WHEN MevcutMiktar <= MinimumStok THEN 1 
                        ELSE 0 
                    END AS KritikStok
                FROM Stok 
                WHERE Aktif = 1
                ORDER BY StokAdi";

			var stoklar = await connection.QueryAsync(sql);

			ViewBag.ToplamStokDegeri = stoklar.Sum(s => (decimal)s.StokDegeri);
			ViewBag.KritikStokSayisi = stoklar.Count(s => (int)s.KritikStok == 1);

			return View(stoklar);
		}

		[HttpGet]
		public async Task<IActionResult> GetDashboardData()
		{
			try
			{
				using var connection = new SqliteConnection(_connectionString);

				// Bugünkü satışlar
				var bugunSatis = await connection.QueryFirstOrDefaultAsync<decimal>(@"
            SELECT COALESCE(SUM(GenelToplam), 0) 
            FROM Satis 
            WHERE DATE(SatisTarihi) = DATE('now')");

				// Aylık satışlar
				var aylikSatis = await connection.QueryFirstOrDefaultAsync<decimal>(@"
            SELECT COALESCE(SUM(GenelToplam), 0) 
            FROM Satis 
            WHERE DATE(SatisTarihi) >= DATE('now', 'start of month')");

				// Toplam cari sayısı
				var cariSayisi = await connection.QueryFirstOrDefaultAsync<int>(@"
            SELECT COUNT(*) 
            FROM Cari 
            WHERE Aktif = 1");

				// Kritik stok sayısı
				var kritikStok = await connection.QueryFirstOrDefaultAsync<int>(@"
            SELECT COUNT(*) 
            FROM Stok 
            WHERE MevcutMiktar <= MinimumStok 
              AND Aktif = 1");

				// Bugünkü kasa durumu
				var bugunKasa = await connection.QueryFirstAsync(@"
            SELECT 
                COALESCE(SUM(CASE WHEN IslemTipi = 'Gelir' THEN Tutar END), 0) as BugunGelir,
                COALESCE(SUM(CASE WHEN IslemTipi = 'Gider' THEN Tutar END), 0) as BugunGider
            FROM Kasa 
            WHERE DATE(Tarih) = DATE('now')");

				// Son 7 günün satış grafiği
				var gunlukSatislar = await connection.QueryAsync(@"
            WITH RECURSIVE dates(date) AS (
                SELECT DATE('now', '-6 days')
                UNION ALL
                SELECT DATE(date, '+1 day')
                FROM dates
                WHERE date < DATE('now')
            )
            SELECT 
                d.date as Tarih,
                COALESCE(SUM(s.GenelToplam), 0) as Tutar
            FROM dates d
            LEFT JOIN Satis s ON DATE(s.SatisTarihi) = d.date
            GROUP BY d.date
            ORDER BY d.date");

				// Son 30 günün satış grafiği (aylık görünüm için)
				var aylikSatislar = await connection.QueryAsync(@"
            WITH RECURSIVE dates(date) AS (
                SELECT DATE('now', '-29 days')
                UNION ALL
                SELECT DATE(date, '+1 day')
                FROM dates
                WHERE date < DATE('now')
            )
            SELECT 
                d.date as Tarih,
                COALESCE(SUM(s.GenelToplam), 0) as Tutar
            FROM dates d
            LEFT JOIN Satis s ON DATE(s.SatisTarihi) = d.date
            GROUP BY d.date
            ORDER BY d.date");

				// Ek istatistikler
				var ekIstatistikler = await connection.QueryFirstAsync(@"
            SELECT 
                COUNT(DISTINCT s.Id) as ToplamSatisSayisi,
                COUNT(DISTINCT c.Id) as AktifCariSayisi,
                COUNT(DISTINCT st.Id) as ToplamStokSayisi,
                COALESCE(SUM(st.MevcutMiktar * st.SatisFiyati), 0) as ToplamStokDegeri
            FROM Satis s
            CROSS JOIN Cari c
            CROSS JOIN Stok st
            WHERE c.Aktif = 1 AND st.Aktif = 1");

				return Json(new
				{
					// Ana kartlar
					bugunSatis,
					aylikSatis,
					cariSayisi,
					kritikStok,

					// Kasa durumu
					bugunGelir = bugunKasa.BugunGelir,
					bugunGider = bugunKasa.BugunGider,
					bugunNetKasa = bugunKasa.BugunGelir - bugunKasa.BugunGider,

					// Grafik verileri
					gunlukSatislar,
					aylikSatislar,

					// Ek istatistikler
					toplamSatisSayisi = ekIstatistikler.ToplamSatisSayisi,
					toplamStokDegeri = ekIstatistikler.ToplamStokDegeri,

					// Bugünkü detaylar
					bugunSatisSayisi = await connection.QueryFirstOrDefaultAsync<int>(@"
                SELECT COUNT(*) 
                FROM Satis 
                WHERE DATE(SatisTarihi) = DATE('now')"),

					ayinGunu = DateTime.Now.Day,
					ayinToplamGunu = DateTime.DaysInMonth(DateTime.Now.Year, DateTime.Now.Month),

					// Performans metrikleri
					ortalamaSatisTutari = bugunSatis > 0 ?
						await connection.QueryFirstOrDefaultAsync<decimal>(@"
                    SELECT AVG(GenelToplam) 
                    FROM Satis 
                    WHERE DATE(SatisTarihi) = DATE('now')") : 0
				});
			}
			catch (Exception ex)
			{
				// Hata durumunda varsayılan değerler döndür
				return Json(new
				{
					bugunSatis = 0,
					aylikSatis = 0,
					cariSayisi = 0,
					kritikStok = 0,
					bugunGelir = 0,
					bugunGider = 0,
					bugunNetKasa = 0,
					gunlukSatislar = new List<object>(),
					aylikSatislar = new List<object>(),
					toplamSatisSayisi = 0,
					toplamStokDegeri = 0,
					bugunSatisSayisi = 0,
					ayinGunu = DateTime.Now.Day,
					ayinToplamGunu = DateTime.DaysInMonth(DateTime.Now.Year, DateTime.Now.Month),
					ortalamaSatisTutari = 0,
					error = true,
					message = "Veriler yüklenirken hata oluştu: " + ex.Message
				});
			}
		}

		// RaporController.cs dosyasındaki GetDashboardData metodunu güncelleyin


		[HttpGet]
		public async Task<IActionResult> GetPerformansMetrikleri()
		{
			try
			{
				using var connection = new SqliteConnection(_connectionString);

				var metriks = await connection.QueryFirstAsync(@"
            SELECT 
                -- Bu ay vs geçen ay karşılaştırması
                COALESCE(SUM(CASE 
                    WHEN DATE(SatisTarihi) >= DATE('now', 'start of month') 
                    THEN GenelToplam END), 0) as BuAySatis,
                    
                COALESCE(SUM(CASE 
                    WHEN DATE(SatisTarihi) >= DATE('now', 'start of month', '-1 month') 
                     AND DATE(SatisTarihi) < DATE('now', 'start of month')
                    THEN GenelToplam END), 0) as GecenAySatis,
                
                -- En çok satan ürün
                (SELECT st.StokAdi 
                 FROM SatisDetay sd 
                 INNER JOIN Stok st ON sd.StokId = st.Id 
                 INNER JOIN Satis s ON sd.SatisId = s.Id
                 WHERE DATE(s.SatisTarihi) >= DATE('now', 'start of month')
                 GROUP BY sd.StokId, st.StokAdi 
                 ORDER BY SUM(sd.Miktar) DESC 
                 LIMIT 1) as EnCokSatanUrun,
                
                -- En yüksek tutarlı satış
                (SELECT MAX(GenelToplam) 
                 FROM Satis 
                 WHERE DATE(SatisTarihi) >= DATE('now', 'start of month')) as EnYuksekSatis
                 
            FROM Satis");

				// Yüzdelik değişim hesapla
				var degisimYuzdesi = metriks.GecenAySatis > 0 ?
					((metriks.BuAySatis - metriks.GecenAySatis) / metriks.GecenAySatis) * 100 : 0;

				return Json(new
				{
					buAySatis = metriks.BuAySatis,
					gecenAySatis = metriks.GecenAySatis,
					degisimYuzdesi = Math.Round(degisimYuzdesi, 2),
					artisVarMi = degisimYuzdesi > 0,
					enCokSatanUrun = metriks.EnCokSatanUrun ?? "Henüz satış yok",
					enYuksekSatis = metriks.EnYuksekSatis
				});
			}
			catch (Exception ex)
			{
				return Json(new { error = true, message = ex.Message });
			}
		}


	}
}