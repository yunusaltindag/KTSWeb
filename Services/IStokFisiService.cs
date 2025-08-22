// IStokFisiService.cs
using Dapper;
using KTSWeb.Data;
using KTSWeb.Exceptions;
using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;
using Microsoft.Data.Sqlite;
using System.Transactions;

namespace KTSWeb.Services
{
	public interface IStokFisiService
	{
		// Fiş İşlemleri
		Task<List<StokFisi>> GetStokFisleriAsync(DateTime? baslangic, DateTime? bitis, string? fisTuru, int? depoId);
		Task<StokFisi> GetStokFisiByIdAsync(int id);
		Task<StokFisiViewModel> GetStokFisiViewModelByIdAsync(int id);
		Task<string> GenerateFisNoAsync(string fisTuru);

		// Fiş Oluşturma
		Task<ServiceResult<int>> CreateStokGirisFisiAsync(StokFisiViewModel model);
		Task<ServiceResult<int>> CreateStokCikisFisiAsync(StokFisiViewModel model);
		Task<ServiceResult<int>> CreateStokTransferFisiAsync(StokTransferViewModel model);
		Task<ServiceResult<int>> CreateStokSayimFisiAsync(StokSayimViewModel model);

		// Fiş İşlemleri
		Task<ServiceResult> OnaylaFisAsync(int fisId, int onaylayanKullaniciId);
		Task<ServiceResult> IptalEtFisAsync(int fisId);
		Task<ServiceResult> DeleteFisAsync(int fisId);

		// Depo İşlemleri
		Task<List<Depo>> GetDepolarAsync();
		Task<StokDepoInfo> GetStokDepoInfoAsync(int stokId, int depoId);
		Task<List<StokSearchResult>> SearchStokByDepoAsync(string searchTerm, int depoId);

		// Stok Hareketi
		Task CreateStokHareketiAsync(StokHareketi hareket);
		Task<List<StokHareketi>> GetStokHareketleriAsync(int? stokId, int? depoId, DateTime? baslangic, DateTime? bitis);
	}

	// Helper Classes
	public class ServiceResult
	{
		public bool Success { get; set; }
		public string Message { get; set; }
	}

	public class ServiceResult<T> : ServiceResult
	{
		public T Data { get; set; }
	}

	public class StokDepoInfo
	{
		public int StokId { get; set; }
		public string StokKodu { get; set; }
		public string StokAdi { get; set; }
		public string Birimi { get; set; }
		public decimal MevcutMiktar { get; set; }
		public decimal MinimumStok { get; set; }
		public decimal MaksimumStok { get; set; }
	}

	public class StokSearchResult
	{
		public int Value { get; set; }
		public string Label { get; set; }
		public string StokKodu { get; set; }
		public string Birimi { get; set; }
		public decimal MevcutMiktar { get; set; }
	}



	public class StokFisiService : IStokFisiService
	{
		private readonly string _connectionString;
		private readonly IRepository<StokFisi> _stokFisiRepository;
		private readonly IRepository<StokFisiDetay> _stokFisiDetayRepository;
		private readonly IRepository<Depo> _depoRepository;
		private readonly IRepository<Stok> _stokRepository;
		private readonly IRepository<StokDepo> _stokDepoRepository;
		private readonly ILogger<StokFisiService> _logger;

		public StokFisiService(
			string connectionString,
			IRepository<StokFisi> stokFisiRepository,
			IRepository<StokFisiDetay> stokFisiDetayRepository,
			IRepository<Depo> depoRepository,
			IRepository<Stok> stokRepository,
			IRepository<StokDepo> stokDepoRepository,
			ILogger<StokFisiService> logger)
		{
			_connectionString = connectionString;
			_stokFisiRepository = stokFisiRepository;
			_stokFisiDetayRepository = stokFisiDetayRepository;
			_depoRepository = depoRepository;
			_stokRepository = stokRepository;
			_stokDepoRepository = stokDepoRepository;
			_logger = logger;
		}

		public async Task<List<StokFisi>> GetStokFisleriAsync(DateTime? baslangic, DateTime? bitis, string? fisTuru, int? depoId)
		{
			using var connection = new SqliteConnection(_connectionString);
			var sql = @"
				SELECT sf.*, d.DepoAdi as KaynakDepoAdi, d2.DepoAdi as HedefDepoAdi
				FROM StokFisi sf
				LEFT JOIN Depo d ON sf.KaynakDepoId = d.Id
				LEFT JOIN Depo d2 ON sf.HedefDepoId = d2.Id
				WHERE 1=1";

			var parameters = new DynamicParameters();

			if (baslangic.HasValue)
			{
				sql += " AND sf.Tarih >= @Baslangic";
				parameters.Add("@Baslangic", baslangic.Value.Date);
			}

			if (bitis.HasValue)
			{
				sql += " AND sf.Tarih <= @Bitis";
				parameters.Add("@Bitis", bitis.Value.Date.AddDays(1).AddSeconds(-1));
			}

			if (!string.IsNullOrEmpty(fisTuru))
			{
				sql += " AND sf.FisTipi = @FisTuru";
				parameters.Add("@FisTuru", fisTuru);
			}

			if (depoId.HasValue)
			{
				sql += " AND (sf.KaynakDepoId = @DepoId OR sf.HedefDepoId = @DepoId)";
				parameters.Add("@DepoId", depoId.Value);
			}

			sql += " ORDER BY sf.Tarih DESC, sf.FisNo DESC";

			var result = await connection.QueryAsync<StokFisi, string, string, StokFisi>(
				sql,
				(fis, kaynakDepoAdi, hedefDepoAdi) =>
				{
					if (fis.KaynakDepo == null) fis.KaynakDepo = new Depo();
					if (fis.HedefDepo == null && fis.HedefDepoId.HasValue) fis.HedefDepo = new Depo();

					fis.KaynakDepo.DepoAdi = kaynakDepoAdi;
					if (fis.HedefDepo != null) fis.HedefDepo.DepoAdi = hedefDepoAdi;

					return fis;
				},
				parameters,
				splitOn: "KaynakDepoAdi,HedefDepoAdi"
			);

			return result.ToList();
		}

		public async Task<StokFisi> GetStokFisiByIdAsync(int id)
		{
			var fis = await _stokFisiRepository.GetByIdAsync(id);
			if (fis == null)
				throw new BusinessLogicException("Stok fişi bulunamadı");

			// Detayları yükle
			fis.Detaylar = await GetStokFisiDetaylariAsync(id);

			return fis;
		}

		public async Task<StokFisiViewModel> GetStokFisiViewModelByIdAsync(int id)
		{
			using var connection = new SqliteConnection(_connectionString);

			// Ana fiş bilgileri
			var fisSql = @"
				SELECT sf.*, 
					   d1.DepoAdi as KaynakDepoAdi,
					   d2.DepoAdi as HedefDepoAdi
				FROM StokFisi sf
				LEFT JOIN Depo d1 ON sf.KaynakDepoId = d1.Id
				LEFT JOIN Depo d2 ON sf.HedefDepoId = d2.Id
				WHERE sf.Id = @Id";

			var fis = await connection.QueryFirstOrDefaultAsync<dynamic>(fisSql, new { Id = id });
			if (fis == null)
				throw new BusinessLogicException("Stok fişi bulunamadı");

			// Detayları getir
			var detaySql = @"
				SELECT sfd.*, 
					   s.StokKodu, s.StokAdi, s.Barkod, s.Birimi
				FROM StokFisiDetay sfd
				INNER JOIN Stok s ON sfd.StokId = s.Id
				WHERE sfd.StokFisiId = @FisId
				ORDER BY sfd.Id";

			var detaylar = await connection.QueryAsync<StokFisiDetayViewModel>(detaySql, new { FisId = id });

			// ViewModel oluştur
			var viewModel = new StokFisiViewModel
			{
				Id = fis.Id,
				FisNo = fis.FisNo,
				FisTuru = fis.FisTipi,
				FisTarihi = fis.Tarih,
				DepoId = fis.KaynakDepoId,
				DepoAdi = fis.KaynakDepoAdi,
				BelgeNo = fis.BelgeNo,
				ReferansNo = fis.ReferansNo,
				Aciklama = fis.Aciklama,
				Durum = fis.Durum,
				ToplamKalem = fis.ToplamKalem,
				ToplamMiktar = fis.ToplamMiktar,
				ToplamTutar = fis.ToplamTutar,
				Detaylar = detaylar.ToList()
			};

			// Transfer fişi ise özel viewmodel döndür
			if (fis.FisTipi == "Transfer" && fis.HedefDepoId != null)
			{
				var transferViewModel = new StokTransferViewModel
				{
					Id = viewModel.Id,
					FisNo = viewModel.FisNo,
					FisTuru = viewModel.FisTuru,
					FisTarihi = viewModel.FisTarihi,
					KaynakDepoId = fis.KaynakDepoId,
					HedefDepoId = fis.HedefDepoId,
					KaynakDepoAdi = fis.KaynakDepoAdi,
					HedefDepoAdi = fis.HedefDepoAdi,
					BelgeNo = viewModel.BelgeNo,
					ReferansNo = viewModel.ReferansNo,
					Aciklama = viewModel.Aciklama,
					Durum = viewModel.Durum,
					ToplamKalem = viewModel.ToplamKalem,
					ToplamMiktar = viewModel.ToplamMiktar,
					ToplamTutar = viewModel.ToplamTutar,
					Detaylar = viewModel.Detaylar
				};
				return transferViewModel;
			}

			return viewModel;
		}

		public async Task<string> GenerateFisNoAsync(string fisTuru)
		{
			using var connection = new SqliteConnection(_connectionString);

			var prefix = fisTuru switch
			{
				"Giriş" => "SG",
				"Çıkış" => "SC",
				"Transfer" => "ST",
				"Sayım" => "SS",
				"Düzeltme" => "SD",
				_ => "SF"
			};

			var yil = DateTime.Now.Year.ToString().Substring(2);
			var ay = DateTime.Now.Month.ToString("D2");

			var sql = @"
				SELECT MAX(CAST(SUBSTR(FisNo, 8) AS INTEGER))
				FROM StokFisi
				WHERE FisNo LIKE @Prefix || '%'";

			var maxNo = await connection.ExecuteScalarAsync<int?>(sql, new { Prefix = $"{prefix}{yil}{ay}" });
			var nextNo = (maxNo ?? 0) + 1;

			return $"{prefix}{yil}{ay}{nextNo:D4}";
		}

		public async Task<ServiceResult<int>> CreateStokGirisFisiAsync(StokFisiViewModel model)
		{
			using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
			try
			{
				// Fiş oluştur
				var fis = new StokFisi
				{
					FisNo = model.FisNo,
					FisTipi = "Giriş",
					Tarih = model.FisTarihi,
					KaynakDepoId = model.DepoId,
					BelgeNo = model.BelgeNo,
					ReferansNo = model.ReferansNo,
					Aciklama = model.Aciklama,
					Durum = "Taslak",
					OlusturmaTarihi = DateTime.Now,
					OlusturanKullaniciId = model.Id // Session'dan alınmalı
				};

				// Özet bilgileri hesapla
				fis.ToplamKalem = model.Detaylar.Count;
				fis.ToplamMiktar = model.Detaylar.Sum(d => d.Miktar);
				fis.ToplamTutar = model.Detaylar.Sum(d => d.ToplamTutar);

				await _stokFisiRepository.InsertAsync(fis);

				// Detayları kaydet
				foreach (var detay in model.Detaylar)
				{
					var fisDetay = new StokFisiDetay
					{
						StokFisiId = fis.Id,
						StokId = detay.StokId,
						Miktar = detay.Miktar,
						Birimi = detay.Birimi,
						BirimFiyat = detay.BirimFiyat,
						ToplamTutar = detay.ToplamTutar,
						Aciklama = detay.Aciklama,
						SeriNo = detay.SeriNo,
						LotNo = detay.LotNo,
						SonKullanmaTarihi = detay.SonKullanmaTarihi
					};

					await _stokFisiDetayRepository.InsertAsync(fisDetay);
				}

				transaction.Complete();
				return new ServiceResult<int> { Success = true, Data = fis.Id };
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok giriş fişi oluşturulurken hata");
				return new ServiceResult<int> { Success = false, Message = "Fiş oluşturulurken hata oluştu" };
			}
		}

		public async Task<ServiceResult<int>> CreateStokCikisFisiAsync(StokFisiViewModel model)
		{
			using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
			try
			{
				// Stok kontrolü yap
				foreach (var detay in model.Detaylar)
				{
					var mevcutStok = await GetStokMiktariAsync(detay.StokId, model.DepoId);
					if (mevcutStok < detay.Miktar)
					{
						var stok = await _stokRepository.GetByIdAsync(detay.StokId);
						throw new YetersizStokException(stok.StokAdi, (int)mevcutStok, (int)detay.Miktar);
					}
				}

				// Fiş oluştur
				var fis = new StokFisi
				{
					FisNo = model.FisNo,
					FisTipi = "Çıkış",
					Tarih = model.FisTarihi,
					KaynakDepoId = model.DepoId,
					BelgeNo = model.BelgeNo,
					ReferansNo = model.ReferansNo,
					Aciklama = model.Aciklama,
					Durum = "Taslak",
					OlusturmaTarihi = DateTime.Now
				};

				// Özet bilgileri hesapla
				fis.ToplamKalem = model.Detaylar.Count;
				fis.ToplamMiktar = model.Detaylar.Sum(d => d.Miktar);
				fis.ToplamTutar = model.Detaylar.Sum(d => d.ToplamTutar);

				await _stokFisiRepository.InsertAsync(fis);

				// Detayları kaydet
				foreach (var detay in model.Detaylar)
				{
					var fisDetay = new StokFisiDetay
					{
						StokFisiId = fis.Id,
						StokId = detay.StokId,
						Miktar = detay.Miktar,
						Birimi = detay.Birimi,
						BirimFiyat = detay.BirimFiyat,
						ToplamTutar = detay.ToplamTutar,
						Aciklama = detay.Aciklama
					};

					await _stokFisiDetayRepository.InsertAsync(fisDetay);
				}

				transaction.Complete();
				return new ServiceResult<int> { Success = true, Data = fis.Id };
			}
			catch (YetersizStokException ex)
			{
				return new ServiceResult<int> { Success = false, Message = ex.UserFriendlyMessage };
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok çıkış fişi oluşturulurken hata");
				return new ServiceResult<int> { Success = false, Message = "Fiş oluşturulurken hata oluştu" };
			}
		}

		public async Task<ServiceResult<int>> CreateStokTransferFisiAsync(StokTransferViewModel model)
		{
			if (model.KaynakDepoId == model.HedefDepoId)
			{
				return new ServiceResult<int> { Success = false, Message = "Kaynak ve hedef depo aynı olamaz" };
			}

			using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
			try
			{
				// Kaynak depoda stok kontrolü
				foreach (var detay in model.Detaylar)
				{
					var mevcutStok = await GetStokMiktariAsync(detay.StokId, model.KaynakDepoId);
					if (mevcutStok < detay.Miktar)
					{
						var stok = await _stokRepository.GetByIdAsync(detay.StokId);
						throw new YetersizStokException(stok.StokAdi, (int)mevcutStok, (int)detay.Miktar);
					}
				}

				// Transfer fişi oluştur
				var fis = new StokFisi
				{
					FisNo = model.FisNo,
					FisTipi = "Transfer",
					Tarih = model.FisTarihi,
					KaynakDepoId = model.KaynakDepoId,
					HedefDepoId = model.HedefDepoId,
					BelgeNo = model.BelgeNo,
					ReferansNo = model.ReferansNo,
					Aciklama = model.Aciklama,
					Durum = "Taslak",
					OlusturmaTarihi = DateTime.Now
				};

				// Özet bilgileri
				fis.ToplamKalem = model.Detaylar.Count;
				fis.ToplamMiktar = model.Detaylar.Sum(d => d.Miktar);

				await _stokFisiRepository.InsertAsync(fis);

				// Detayları kaydet
				foreach (var detay in model.Detaylar)
				{
					var fisDetay = new StokFisiDetay
					{
						StokFisiId = fis.Id,
						StokId = detay.StokId,
						Miktar = detay.Miktar,
						Birimi = detay.Birimi,
						Aciklama = detay.Aciklama
					};

					await _stokFisiDetayRepository.InsertAsync(fisDetay);
				}

				transaction.Complete();
				return new ServiceResult<int> { Success = true, Data = fis.Id };
			}
			catch (YetersizStokException ex)
			{
				return new ServiceResult<int> { Success = false, Message = ex.UserFriendlyMessage };
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok transfer fişi oluşturulurken hata");
				return new ServiceResult<int> { Success = false, Message = "Transfer fişi oluşturulurken hata oluştu" };
			}
		}

		public async Task<ServiceResult<int>> CreateStokSayimFisiAsync(StokSayimViewModel model)
		{
			using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
			try
			{
				// Sayım fişi oluştur
				var fis = new StokFisi
				{
					FisNo = model.FisNo,
					FisTipi = "Sayım",
					Tarih = model.FisTarihi,
					KaynakDepoId = model.DepoId,
					BelgeNo = model.BelgeNo,
					Aciklama = model.Aciklama,
					Durum = "Taslak",
					OlusturmaTarihi = DateTime.Now
				};

				await _stokFisiRepository.InsertAsync(fis);

				// Sayım detaylarını kaydet
				foreach (var detay in model.SayimDetaylari)
				{
					var fisDetay = new StokFisiDetay
					{
						StokFisiId = fis.Id,
						StokId = detay.StokId,
						Miktar = detay.MevcutMiktar,
						SayilanMiktar = detay.SayilanMiktar,
						FarkMiktar = detay.FarkMiktar,
						Birimi = detay.Birimi,
						Aciklama = detay.Aciklama
					};

					await _stokFisiDetayRepository.InsertAsync(fisDetay);
				}

				transaction.Complete();
				return new ServiceResult<int> { Success = true, Data = fis.Id };
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Stok sayım fişi oluşturulurken hata");
				return new ServiceResult<int> { Success = false, Message = "Sayım fişi oluşturulurken hata oluştu" };
			}
		}

		public async Task<ServiceResult> OnaylaFisAsync(int fisId, int onaylayanKullaniciId)
		{
			using var transaction = new TransactionScope(TransactionScopeAsyncFlowOption.Enabled);
			try
			{
				var fis = await GetStokFisiByIdAsync(fisId);
				if (fis.Durum != "Taslak")
				{
					return new ServiceResult { Success = false, Message = "Sadece taslak fişler onaylanabilir" };
				}

				// Fişi onayla
				fis.Durum = "Onaylandı";
				fis.OnayTarihi = DateTime.Now;
				fis.OnaylayanKullaniciId = onaylayanKullaniciId;

				await _stokFisiRepository.UpdateAsync(fis);

				// Stok hareketlerini oluştur
				foreach (var detay in fis.Detaylar)
				{
					switch (fis.FisTipi)
					{
						case "Giriş":
							await UpdateStokMiktariAsync(detay.StokId, fis.KaynakDepoId, detay.Miktar);
							break;
						case "Çıkış":
							await UpdateStokMiktariAsync(detay.StokId, fis.KaynakDepoId, -detay.Miktar);
							break;
						case "Transfer":
							await UpdateStokMiktariAsync(detay.StokId, fis.KaynakDepoId, -detay.Miktar);
							await UpdateStokMiktariAsync(detay.StokId, fis.HedefDepoId.Value, detay.Miktar);
							break;
						case "Sayım":
							if (detay.FarkMiktar.HasValue && detay.FarkMiktar.Value != 0)
							{
								await UpdateStokMiktariAsync(detay.StokId, fis.KaynakDepoId, detay.FarkMiktar.Value);
							}
							break;
					}

					// Stok hareketi kaydet
					await CreateStokHareketiAsync(new StokHareketi
					{
						StokId = detay.StokId,
						DepoId = fis.KaynakDepoId,
						HareketTipi = fis.FisTipi,
						Tarih = fis.Tarih,
						Miktar = detay.Miktar,
						BirimFiyat = detay.BirimFiyat,
						BelgeNo = fis.FisNo,
						Aciklama = $"{fis.FisTipi} Fişi - {fis.FisNo}",
						StokFisiId = fis.Id,
						SatisId = detay.Id,
						OlusturanKullaniciId = onaylayanKullaniciId
					});
				}

				transaction.Complete();
				return new ServiceResult { Success = true, Message = "Fiş başarıyla onaylandı" };
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Fiş onaylanırken hata: {FisId}", fisId);
				return new ServiceResult { Success = false, Message = "Fiş onaylanırken hata oluştu" };
			}
		}

		public async Task<ServiceResult> IptalEtFisAsync(int fisId)
		{
			try
			{
				var fis = await GetStokFisiByIdAsync(fisId);
				if (fis.Durum == "İptal")
				{
					return new ServiceResult { Success = false, Message = "Fiş zaten iptal edilmiş" };
				}

				if (fis.Durum == "Onaylandı")
				{
					return new ServiceResult { Success = false, Message = "Onaylanmış fişler iptal edilemez" };
				}

				fis.Durum = "İptal";
				fis.GuncellemeTarihi = DateTime.Now;

				await _stokFisiRepository.UpdateAsync(fis);

				return new ServiceResult { Success = true, Message = "Fiş başarıyla iptal edildi" };
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Fiş iptal edilirken hata: {FisId}", fisId);
				return new ServiceResult { Success = false, Message = "Fiş iptal edilirken hata oluştu" };
			}
		}

		public async Task<ServiceResult> DeleteFisAsync(int fisId)
		{
			try
			{
				var fis = await GetStokFisiByIdAsync(fisId);
				if (fis.Durum == "Onaylandı")
				{
					return new ServiceResult { Success = false, Message = "Onaylanmış fişler silinemez" };
				}

				// Önce detayları sil
				foreach (var detay in fis.Detaylar)
				{
					await _stokFisiDetayRepository.DeleteAsync(detay.Id);
				}

				// Sonra fişi sil
				await _stokFisiRepository.DeleteAsync(fisId);

				return new ServiceResult { Success = true, Message = "Fiş başarıyla silindi" };
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Fiş silinirken hata: {FisId}", fisId);
				return new ServiceResult { Success = false, Message = "Fiş silinirken hata oluştu" };
			}
		}

		public async Task<List<Depo>> GetDepolarAsync()
		{
			return await _depoRepository.GetAllAsync(d => d.Aktif);
		}

		public async Task<StokDepoInfo> GetStokDepoInfoAsync(int stokId, int depoId)
		{
			using var connection = new SqliteConnection(_connectionString);
			var sql = @"
				SELECT s.Id as StokId, s.StokKodu, s.StokAdi, s.Birimi,
					   COALESCE(sd.Miktar, 0) as MevcutMiktar,
					   COALESCE(sd.MinimumStok, 0) as MinimumStok,
					   COALESCE(sd.MaksimumStok, 0) as MaksimumStok
				FROM Stok s
				LEFT JOIN StokDepo sd ON s.Id = sd.StokId AND sd.DepoId = @DepoId
				WHERE s.Id = @StokId";

			return await connection.QueryFirstOrDefaultAsync<StokDepoInfo>(sql, new { StokId = stokId, DepoId = depoId });
		}

		public async Task<List<StokSearchResult>> SearchStokByDepoAsync(string searchTerm, int depoId)
		{
			using var connection = new SqliteConnection(_connectionString);
			var sql = @"
				SELECT s.Id as Value, 
					   s.StokAdi || ' (' || s.StokKodu || ')' as Label,
					   s.StokKodu,
					   s.Birimi,
					   COALESCE(sd.Miktar, 0) as MevcutMiktar
				FROM Stok s
				LEFT JOIN StokDepo sd ON s.Id = sd.StokId AND sd.DepoId = @DepoId
				WHERE s.Aktif = 1 
				  AND (s.StokKodu LIKE @Search OR s.StokAdi LIKE @Search OR s.Barkod LIKE @Search)
				ORDER BY s.StokAdi
				LIMIT 20";

			var results = await connection.QueryAsync<StokSearchResult>(
				sql,
				new { DepoId = depoId, Search = $"%{searchTerm}%" }
			);

			return results.ToList();
		}

		public async Task CreateStokHareketiAsync(StokHareketi hareket)
		{
			using var connection = new SqliteConnection(_connectionString);
			var sql = @"
				INSERT INTO StokHareket (StokId, DepoId, HareketTuru, Tarih, Miktar, 
					OncekiMiktar, SonrakiMiktar, BirimFiyat, ToplamTutar, BelgeNo, 
					Aciklama, StokFisiId, StokFisiDetayId, SatisId, AlisId, 
					OlusturmaTarihi, OlusturanKullaniciId)
				VALUES (@StokId, @DepoId, @HareketTuru, @Tarih, @Miktar, 
					@OncekiMiktar, @SonrakiMiktar, @BirimFiyat, @ToplamTutar, @BelgeNo, 
					@Aciklama, @StokFisiId, @StokFisiDetayId, @SatisId, @AlisId, 
					@OlusturmaTarihi, @OlusturanKullaniciId)";

			await connection.ExecuteAsync(sql, hareket);
		}

		public async Task<List<StokHareketi>> GetStokHareketleriAsync(int? stokId, int? depoId, DateTime? baslangic, DateTime? bitis)
		{
			using var connection = new SqliteConnection(_connectionString);
			var sql = @"
				SELECT sh.*, s.StokKodu, s.StokAdi, d.DepoAdi
				FROM StokHareket sh
				INNER JOIN Stok s ON sh.StokId = s.Id
				INNER JOIN Depo d ON sh.DepoId = d.Id
				WHERE 1=1";

			var parameters = new DynamicParameters();

			if (stokId.HasValue)
			{
				sql += " AND sh.StokId = @StokId";
				parameters.Add("@StokId", stokId.Value);
			}

			if (depoId.HasValue)
			{
				sql += " AND sh.DepoId = @DepoId";
				parameters.Add("@DepoId", depoId.Value);
			}

			if (baslangic.HasValue)
			{
				sql += " AND sh.Tarih >= @Baslangic";
				parameters.Add("@Baslangic", baslangic.Value.Date);
			}

			if (bitis.HasValue)
			{
				sql += " AND sh.Tarih <= @Bitis";
				parameters.Add("@Bitis", bitis.Value.Date.AddDays(1).AddSeconds(-1));
			}

			sql += " ORDER BY sh.Tarih DESC, sh.Id DESC";

			var result = await connection.QueryAsync<StokHareketi>(sql, parameters);
			return result.ToList();
		}

		// Private helper methods
		private async Task<List<StokFisiDetay>> GetStokFisiDetaylariAsync(int fisId)
		{
			return await _stokFisiDetayRepository.GetAllAsync(d => d.StokFisiId == fisId);
		}

		private async Task<decimal> GetStokMiktariAsync(int stokId, int depoId)
		{
			using var connection = new SqliteConnection(_connectionString);
			var sql = "SELECT COALESCE(Miktar, 0) FROM StokDepo WHERE StokId = @StokId AND DepoId = @DepoId";
			return await connection.ExecuteScalarAsync<decimal>(sql, new { StokId = stokId, DepoId = depoId });
		}

		private async Task UpdateStokMiktariAsync(int stokId, int depoId, decimal miktar)
		{
			using var connection = new SqliteConnection(_connectionString);

			// Mevcut kayıt var mı kontrol et
			var checkSql = "SELECT Id FROM StokDepo WHERE StokId = @StokId AND DepoId = @DepoId";
			var existingId = await connection.ExecuteScalarAsync<int?>(checkSql, new { StokId = stokId, DepoId = depoId });

			if (existingId.HasValue)
			{
				// Güncelle
				var updateSql = @"
					UPDATE StokDepo 
					SET Miktar = Miktar + @Miktar, 
						SonHareketTarihi = @Tarih,
						GuncellemeTarihi = @Tarih
					WHERE StokId = @StokId AND DepoId = @DepoId";

				await connection.ExecuteAsync(updateSql, new { StokId = stokId, DepoId = depoId, Miktar = miktar, Tarih = DateTime.Now });
			}
			else
			{
				// Yeni kayıt oluştur
				var insertSql = @"
					INSERT INTO StokDepo (StokId, DepoId, Miktar, MinimumStok, MaksimumStok, SonHareketTarihi, OlusturmaTarihi)
					VALUES (@StokId, @DepoId, @Miktar, 0, 0, @Tarih, @Tarih)";

				await connection.ExecuteAsync(insertSql, new { StokId = stokId, DepoId = depoId, Miktar = miktar, Tarih = DateTime.Now });
			}
		}
	}
}
