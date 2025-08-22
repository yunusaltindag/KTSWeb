using Dapper;
using KTSWeb.Data;
using KTSWeb.Exceptions;
using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;
using Microsoft.Data.Sqlite;

namespace KTSWeb.Services
{
	public class KasaService : IKasaService
	{
		private readonly string _connectionString;
		private readonly IRepository<KasaTanim> _kasaRepository;
		private readonly IRepository<KasaHareketi> _hareketRepository;
		private readonly IRepository<ParaBirimi> _paraBirimiRepository;
		private readonly IDovizService _dovizService;
		private readonly ILogger<KasaService> _logger;

		public KasaService(
			string connectionString,
			IRepository<KasaTanim> kasaRepository,
			IRepository<KasaHareketi> hareketRepository,
			IRepository<ParaBirimi> paraBirimiRepository,
			IDovizService dovizService,
			ILogger<KasaService> logger)
		{
			_connectionString = connectionString;
			_kasaRepository = kasaRepository;
			_hareketRepository = hareketRepository;
			_paraBirimiRepository = paraBirimiRepository;
			_dovizService = dovizService;
			_logger = logger;
		}

		#region Kasa Tanım İşlemleri

		public async Task<IEnumerable<KasaTanim>> GetAktifKasalarAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryAsync<KasaTanim>(
				"SELECT * FROM KasaTanim WHERE Aktif = 1 ORDER BY KasaAdi");
		}

		public async Task<KasaTanim?> GetKasaByIdAsync(int kasaId)
		{
			return await _kasaRepository.GetByIdAsync(kasaId);
		}

		public async Task<int> CreateKasaAsync(KasaTanim kasa)
		{
			// Kasa adı benzersizlik kontrolü
			using var connection = new SqliteConnection(_connectionString);
			var existing = await connection.QueryFirstOrDefaultAsync<KasaTanim>(
				"SELECT * FROM KasaTanim WHERE KasaAdi = @KasaAdi AND Aktif = 1",
				new { kasa.KasaAdi });

			if (existing != null)
			{
				throw new DuplicateEntryException("kasa adı", kasa.KasaAdi);
			}

			// Kasa kodu otomatik oluştur
			if (string.IsNullOrEmpty(kasa.KasaKodu))
			{
				kasa.KasaKodu = await GenerateKasaKoduAsync();
			}

			kasa.MevcutBakiye = kasa.BaslangicBakiyesi;
			var kasaId = await _kasaRepository.InsertAsync(kasa);

			// Başlangıç bakiyesi varsa hareket oluştur
			if (kasa.BaslangicBakiyesi > 0)
			{
				var hareket = new KasaHareketi
				{
					KasaId = kasaId,
					IslemTipi = "Gelir",
					Aciklama = "Başlangıç bakiyesi",
					Tutar = kasa.BaslangicBakiyesi,
					ParaBirimi = kasa.ParaBirimi,
					DovizKuru = 1.00m,
					TutarTL = kasa.BaslangicBakiyesi,
					ReferansNo = await GenerateReferansNoAsync("BASLANGIC")
				};

				await _hareketRepository.InsertAsync(hareket);
			}

			_logger.LogInformation("Yeni kasa oluşturuldu: {KasaAdi}", kasa.KasaAdi);
			return kasaId;
		}

		public async Task<bool> UpdateKasaAsync(KasaTanim kasa)
		{
			kasa.GuncellemeTarihi = DateTime.Now;
			return await _kasaRepository.UpdateAsync(kasa);
		}

		public async Task<bool> DeleteKasaAsync(int kasaId)
		{
			// Önce hareketleri kontrol et
			using var connection = new SqliteConnection(_connectionString);
			var hareketSayisi = await connection.QueryFirstAsync<int>(
				"SELECT COUNT(*) FROM KasaHareketi WHERE KasaId = @KasaId",
				new { KasaId = kasaId });

			if (hareketSayisi > 0)
			{
				throw new BusinessLogicException("Bu kasada hareketler bulunduğu için silinemez");
			}

			return await _kasaRepository.DeleteAsync(kasaId);
		}

		#endregion

		#region Kasa Hareket İşlemleri

		public async Task<int> AddKasaHareketiAsync(KasaHareketi hareket)
		{
			// Döviz kuru hesapla
			if (hareket.ParaBirimi != "TRY")
			{
				hareket.DovizKuru = await _dovizService.GetKurAsync(hareket.ParaBirimi);
				hareket.TutarTL = hareket.Tutar * hareket.DovizKuru;
			}
			else
			{
				hareket.DovizKuru = 1.00m;
				hareket.TutarTL = hareket.Tutar;
			}

			// Referans no oluştur
			if (string.IsNullOrEmpty(hareket.ReferansNo))
			{
				hareket.ReferansNo = await GenerateReferansNoAsync(hareket.IslemTipi);
			}

			var hareketId = await _hareketRepository.InsertAsync(hareket);

			// Kasa bakiyesini güncelle
			await UpdateKasaBakiyeAsync(hareket.KasaId, hareket.Tutar, hareket.IslemTipi);

			_logger.LogInformation("Kasa hareketi eklendi: {IslemTipi} - {Tutar}", hareket.IslemTipi, hareket.Tutar);
			return hareketId;
		}

		public async Task<bool> UpdateKasaHareketiAsync(KasaHareketi hareket)
		{
			// Eski hareketi al ve bakiyeyi tersine çevir
			var eskiHareket = await _hareketRepository.GetByIdAsync(hareket.Id);
			if (eskiHareket == null)
			{
				throw new KeyNotFoundException("Hareket bulunamadı");
			}

			// Eski hareketi bakiyeden çıkar
			var tersTip = eskiHareket.IslemTipi == "Gelir" ? "Gider" : "Gelir";
			await UpdateKasaBakiyeAsync(eskiHareket.KasaId, eskiHareket.Tutar, tersTip);

			// Yeni hareketi güncelle
			var result = await _hareketRepository.UpdateAsync(hareket);

			// Yeni hareketi bakiyeye ekle
			await UpdateKasaBakiyeAsync(hareket.KasaId, hareket.Tutar, hareket.IslemTipi);

			return result;
		}

		public async Task<bool> DeleteKasaHareketiAsync(int hareketId)
		{
			var hareket = await _hareketRepository.GetByIdAsync(hareketId);
			if (hareket == null)
			{
				throw new KeyNotFoundException("Hareket bulunamadı");
			}

			// Bakiyeyi tersine çevir
			var tersTip = hareket.IslemTipi == "Gelir" ? "Gider" : "Gelir";
			await UpdateKasaBakiyeAsync(hareket.KasaId, hareket.Tutar, tersTip);

			return await _hareketRepository.DeleteAsync(hareketId);
		}

		#endregion

		#region Transfer İşlemleri

		public async Task<bool> KasaTransferAsync(KasaTransferViewModel transfer)
		{
			if (transfer.KaynakKasaId == transfer.HedefKasaId)
			{
				throw new BusinessLogicException("Kaynak ve hedef kasa aynı olamaz");
			}

			var kaynakKasa = await GetKasaByIdAsync(transfer.KaynakKasaId);
			var hedefKasa = await GetKasaByIdAsync(transfer.HedefKasaId);

			if (kaynakKasa == null || hedefKasa == null)
			{
				throw new BusinessLogicException("Geçersiz kasa seçimi");
			}

			if (kaynakKasa.MevcutBakiye < transfer.Tutar)
			{
				throw new KasaYetersizBakiyeException(kaynakKasa.KasaAdi, kaynakKasa.MevcutBakiye, transfer.Tutar);
			}

			var transferGrupId = Guid.NewGuid().GetHashCode();

			// Kaynak kasadan çıkış
			var cikisHareket = new KasaHareketi
			{
				KasaId = transfer.KaynakKasaId,
				IslemTipi = "Gider",
				Aciklama = $"Transfer - {hedefKasa.KasaAdi}'ya",
				Tutar = transfer.Tutar,
				ParaBirimi = kaynakKasa.ParaBirimi,
				HedefKasaId = transfer.HedefKasaId,
				TransferGrupId = transferGrupId,
				ReferansNo = transfer.ReferansNo,
				Tarih = transfer.Tarih
			};

			// Hedef kasaya giriş
			var girisHareket = new KasaHareketi
			{
				KasaId = transfer.HedefKasaId,
				IslemTipi = "Gelir",
				Aciklama = $"Transfer - {kaynakKasa.KasaAdi}'dan",
				Tutar = transfer.Tutar,
				ParaBirimi = hedefKasa.ParaBirimi,
				HedefKasaId = transfer.KaynakKasaId,
				TransferGrupId = transferGrupId,
				ReferansNo = transfer.ReferansNo,
				Tarih = transfer.Tarih
			};

			// Para birimi farklıysa çevir
			if (kaynakKasa.ParaBirimi != hedefKasa.ParaBirimi)
			{
				girisHareket.Tutar = await ConvertCurrencyAsync(transfer.Tutar, kaynakKasa.ParaBirimi, hedefKasa.ParaBirimi);
			}

			await AddKasaHareketiAsync(cikisHareket);
			await AddKasaHareketiAsync(girisHareket);

			_logger.LogInformation("Kasa transferi tamamlandı: {Kaynak} -> {Hedef}, {Tutar}",
				kaynakKasa.KasaAdi, hedefKasa.KasaAdi, transfer.Tutar);

			return true;
		}

		#endregion

		#region Bakiye İşlemleri

		public async Task<decimal> GetKasaBakiyeAsync(int kasaId)
		{
			using var connection = new SqliteConnection(_connectionString);
			var bakiye = await connection.QueryFirstOrDefaultAsync<decimal?>(
				"SELECT MevcutBakiye FROM KasaTanim WHERE Id = @KasaId",
				new { KasaId = kasaId });

			return bakiye ?? 0;
		}

		public async Task<IEnumerable<KasaBakiyeOzet>> GetTumKasaBakiyeleriAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryAsync<KasaBakiyeOzet>(@"
                SELECT 
                    k.Id as KasaId,
                    k.KasaAdi,
                    k.ParaBirimi,
                    k.MevcutBakiye,
                    k.KasaTuru,
                    COALESCE(h.BugunGelir, 0) as BugunGelir,
                    COALESCE(h.BugunGider, 0) as BugunGider,
                    COALESCE(h.BugunGelir, 0) - COALESCE(h.BugunGider, 0) as BugunNet
                FROM KasaTanim k
                LEFT JOIN (
                    SELECT 
                        KasaId,
                        SUM(CASE WHEN IslemTipi = 'Gelir' THEN Tutar ELSE 0 END) as BugunGelir,
                        SUM(CASE WHEN IslemTipi = 'Gider' THEN Tutar ELSE 0 END) as BugunGider
                    FROM KasaHareketi 
                    WHERE DATE(Tarih) = DATE('now')
                    GROUP BY KasaId
                ) h ON k.Id = h.KasaId
                WHERE k.Aktif = 1
                ORDER BY k.KasaAdi");
		}

		public async Task<bool> UpdateKasaBakiyeAsync(int kasaId, decimal tutar, string islemTipi)
		{
			using var connection = new SqliteConnection(_connectionString);

			var sql = islemTipi == "Gelir"
				? "UPDATE KasaTanim SET MevcutBakiye = MevcutBakiye + @Tutar, GuncellemeTarihi = @Tarih WHERE Id = @KasaId"
				: "UPDATE KasaTanim SET MevcutBakiye = MevcutBakiye - @Tutar, GuncellemeTarihi = @Tarih WHERE Id = @KasaId";

			var result = await connection.ExecuteAsync(sql, new
			{
				Tutar = tutar,
				KasaId = kasaId,
				Tarih = DateTime.Now
			});

			return result > 0;
		}

		#endregion

		#region Raporlama

		public async Task<IEnumerable<KasaHareketi>> GetKasaHareketleriAsync(int kasaId, DateTime? baslangic = null, DateTime? bitis = null)
		{
			using var connection = new SqliteConnection(_connectionString);

			var whereClause = "WHERE KasaId = @KasaId";
			if (baslangic.HasValue)
				whereClause += " AND DATE(Tarih) >= DATE(@Baslangic)";
			if (bitis.HasValue)
				whereClause += " AND DATE(Tarih) <= DATE(@Bitis)";

			return await connection.QueryAsync<KasaHareketi>($@"
                SELECT * FROM KasaHareketi 
                {whereClause}
                ORDER BY Tarih DESC, Id DESC",
				new { KasaId = kasaId, Baslangic = baslangic, Bitis = bitis });
		}

		public async Task<object> GetKasaOzetAsync(int kasaId, DateTime tarih)
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryFirstAsync(@"
                SELECT 
                    COALESCE(SUM(CASE WHEN IslemTipi = 'Gelir' THEN Tutar END), 0) as ToplamGelir,
                    COALESCE(SUM(CASE WHEN IslemTipi = 'Gider' THEN Tutar END), 0) as ToplamGider,
                    COUNT(CASE WHEN IslemTipi = 'Gelir' THEN 1 END) as GelirSayisi,
                    COUNT(CASE WHEN IslemTipi = 'Gider' THEN 1 END) as GiderSayisi
                FROM KasaHareketi 
                WHERE KasaId = @KasaId AND DATE(Tarih) = DATE(@Tarih)",
				new { KasaId = kasaId, Tarih = tarih.ToString("yyyy-MM-dd") });
		}

		#endregion

		#region Para Birimi İşlemleri

		public async Task<IEnumerable<ParaBirimi>> GetParaBirimleriAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryAsync<ParaBirimi>(
				"SELECT * FROM ParaBirimi WHERE Aktif = 1 ORDER BY Sira, Ad");
		}

		public async Task<decimal> ConvertCurrencyAsync(decimal tutar, string kaynakPB, string hedefPB)
		{
			if (kaynakPB == hedefPB)
				return tutar;

			var kaynakKur = kaynakPB == "TRY" ? 1.00m : await _dovizService.GetKurAsync(kaynakPB);
			var hedefKur = hedefPB == "TRY" ? 1.00m : await _dovizService.GetKurAsync(hedefPB);

			// Önce TL'ye çevir, sonra hedef para birimine
			var tutarTL = tutar * kaynakKur;
			return tutarTL / hedefKur;
		}

		#endregion

		#region Private Methods

		private async Task<string> GenerateKasaKoduAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			var maxKod = await connection.QueryFirstOrDefaultAsync<string>(
				"SELECT KasaKodu FROM KasaTanim WHERE KasaKodu LIKE 'K%' ORDER BY KasaKodu DESC LIMIT 1");

			if (string.IsNullOrEmpty(maxKod))
				return "K001";

			var numPart = maxKod.Substring(1);
			if (int.TryParse(numPart, out int num))
			{
				return $"K{(num + 1):D3}";
			}

			return "K001";
		}

		private async Task<string> GenerateReferansNoAsync(string islemTipi)
		{
			var prefix = islemTipi switch
			{
				"Gelir" => "GEL",
				"Gider" => "GID",
				"Transfer" => "TRF",
				_ => "KAS"
			};

			using var connection = new SqliteConnection(_connectionString);
			var maxRef = await connection.QueryFirstOrDefaultAsync<string>($@"
                SELECT ReferansNo FROM KasaHareketi 
                WHERE ReferansNo LIKE '{prefix}%' 
                ORDER BY ReferansNo DESC LIMIT 1");

			if (string.IsNullOrEmpty(maxRef))
				return $"{prefix}{DateTime.Now:yyyyMMdd}001";

			var datePart = DateTime.Now.ToString("yyyyMMdd");
			if (maxRef.Contains(datePart))
			{
				var numPart = maxRef.Substring(maxRef.Length - 3);
				if (int.TryParse(numPart, out int num))
				{
					return $"{prefix}{datePart}{(num + 1):D3}";
				}
			}

			return $"{prefix}{datePart}001";
		}

		#endregion
	}

}
