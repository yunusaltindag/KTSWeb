using Dapper;
using KTSWeb.Data;
using KTSWeb.Exceptions;
using KTSWeb.Models.Entities;
using Microsoft.Data.Sqlite;

namespace KTSWeb.Services
{
	public class DepoService : IDepoService
	{
		private readonly IRepository<Depo> _depoRepository;
		private readonly IRepository<StokDepo> _stokDepoRepository;
		private readonly string _connectionString;
		private readonly ILogger<DepoService> _logger;

		public DepoService(
			IRepository<Depo> depoRepository,
			IRepository<StokDepo> stokDepoRepository,
			string connectionString,
			ILogger<DepoService> logger)
		{
			_depoRepository = depoRepository;
			_stokDepoRepository = stokDepoRepository;
			_connectionString = connectionString;
			_logger = logger;
		}

		public async Task<IEnumerable<Depo>> GetAllDepoAsync()
		{
			return await _depoRepository.GetAllAsync();
		}

		public async Task<Depo> GetDepoByIdAsync(int id)
		{
			var depo = await _depoRepository.GetByIdAsync(id);
			if (depo == null)
				throw new BusinessLogicException($"Depo bulunamadı (ID: {id})");

			return depo;
		}

		public async Task<Depo> CreateDepoAsync(Depo depo)
		{
			// Validasyonlar
			if (string.IsNullOrWhiteSpace(depo.DepoKodu))
				throw new ValidationException("Depo kodu boş olamaz");

			if (string.IsNullOrWhiteSpace(depo.DepoAdi))
				throw new ValidationException("Depo adı boş olamaz");

			if (await IsDepoKoduExistsAsync(depo.DepoKodu))
				throw new DuplicateEntryException("Depo kodu", depo.DepoKodu);

			depo.OlusturmaTarihi = DateTime.Now;
			var id = await _depoRepository.InsertAsync(depo);
			depo.Id = id;

			_logger.LogInformation("Yeni depo oluşturuldu: {DepoAdi} ({DepoKodu})", depo.DepoAdi, depo.DepoKodu);
			return depo;
		}

		public async Task<bool> UpdateDepoAsync(Depo depo)
		{
			var mevcutDepo = await _depoRepository.GetByIdAsync(depo.Id);
			if (mevcutDepo == null)
				throw new BusinessLogicException($"Güncellenecek depo bulunamadı (ID: {depo.Id})");

			if (await IsDepoKoduExistsAsync(depo.DepoKodu, depo.Id))
				throw new DuplicateEntryException("Depo kodu", depo.DepoKodu);

			depo.GuncellemeTarihi = DateTime.Now;
			var result = await _depoRepository.UpdateAsync(depo);

			if (result)
			{
				_logger.LogInformation("Depo güncellendi: {DepoAdi} ({DepoKodu})", depo.DepoAdi, depo.DepoKodu);
			}

			return result;
		}

		public async Task<bool> DeleteDepoAsync(int id)
		{
			var depo = await _depoRepository.GetByIdAsync(id);
			if (depo == null)
				throw new BusinessLogicException($"Silinecek depo bulunamadı (ID: {id})");

			// Depo kullanımda mı kontrol et
			var stokDepoKayitlari = await GetStokDepoListByDepoIdAsync(id);
			if (stokDepoKayitlari.Any(sd => sd.Miktar > 0))
			{
				throw new BusinessLogicException("Bu depoda stok bulunduğu için silinemez");
			}

			// StokFisi kontrolü - bu depoyla ilişkili fiş var mı?
			using var connection = new SqliteConnection(_connectionString);
			var fisVarMi = await connection.QueryFirstOrDefaultAsync<int>(
				"SELECT COUNT(*) FROM StokFisi WHERE KaynakDepoId = @DepoId OR HedefDepoId = @DepoId",
				new { DepoId = id });

			if (fisVarMi > 0)
			{
				throw new BusinessLogicException("Bu depoyla ilişkili stok fişleri bulunduğu için silinemez");
			}

			var result = await _depoRepository.DeleteAsync(id);
			if (result)
			{
				_logger.LogInformation("Depo silindi: {DepoAdi}", depo.DepoAdi);
			}

			return result;
		}

		public async Task<string> GenerateDepoKoduAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			var lastNumber = await connection.QueryFirstOrDefaultAsync<int>(
				"SELECT COALESCE(MAX(CAST(SUBSTR(DepoKodu, 4) AS INTEGER)), 0) FROM Depo WHERE DepoKodu LIKE 'DEP%'");

			return $"DEP{(lastNumber + 1):D3}";
		}

		public async Task<bool> IsDepoKoduExistsAsync(string depoKodu, int? excludeId = null)
		{
			using var connection = new SqliteConnection(_connectionString);
			var query = "SELECT COUNT(*) FROM Depo WHERE DepoKodu = @DepoKodu";
			var parameters = new { DepoKodu = depoKodu };

			

			if (excludeId.HasValue)
			{
				query += " AND Id != @ExcludeId";
			}

			var count = await connection.QueryFirstOrDefaultAsync<int>(query, parameters);
			return count > 0;
		}

		public async Task<IEnumerable<StokDepo>> GetStokDepoListByDepoIdAsync(int depoId)
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryAsync<StokDepo, Stok, StokDepo>(
				@"SELECT sd.*, s.* 
                  FROM StokDepo sd 
                  INNER JOIN Stok s ON sd.StokId = s.Id 
                  WHERE sd.DepoId = @DepoId",
				(stokDepo, stok) =>
				{
					stokDepo.Stok = stok;
					return stokDepo;
				},
				new { DepoId = depoId },
				splitOn: "Id");
		}

		public async Task<StokDepo> GetStokDepoAsync(int stokId, int depoId)
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryFirstOrDefaultAsync<StokDepo>(
				"SELECT * FROM StokDepo WHERE StokId = @StokId AND DepoId = @DepoId",
				new { StokId = stokId, DepoId = depoId });
		}

		public async Task<bool> UpdateStokDepoMiktarAsync(int stokId, int depoId, int miktar, string islemTipi)
		{
			using var connection = new SqliteConnection(_connectionString);
			using var transaction = connection.BeginTransaction();

			try
			{
				// Mevcut StokDepo kaydını bul veya oluştur
				var stokDepo = await connection.QueryFirstOrDefaultAsync<StokDepo>(
					"SELECT * FROM StokDepo WHERE StokId = @StokId AND DepoId = @DepoId",
					new { StokId = stokId, DepoId = depoId }, transaction);

				if (stokDepo == null)
				{
					// Yeni kayıt oluştur
					stokDepo = new StokDepo
					{
						StokId = stokId,
						DepoId = depoId,
						Miktar = 0
					};

					await connection.ExecuteAsync(
						@"INSERT INTO StokDepo (StokId, DepoId, Miktar, SonHareketTarihi) 
                          VALUES (@StokId, @DepoId, @Miktar, @SonHareketTarihi)",
						new
						{
							StokId = stokId,
							DepoId = depoId,
							Miktar = 0,
							SonHareketTarihi = DateTime.Now
						}, transaction);

					stokDepo = await connection.QueryFirstOrDefaultAsync<StokDepo>(
						"SELECT * FROM StokDepo WHERE StokId = @StokId AND DepoId = @DepoId",
						new { StokId = stokId, DepoId = depoId }, transaction);
				}

				// Miktar güncelleme
				int yeniMiktar;
				switch (islemTipi.ToLower())
				{
					case "giriş":
					case "giris":
						yeniMiktar = stokDepo.Miktar + miktar;
						break;
					case "çıkış":
					case "cikis":
						yeniMiktar = stokDepo.Miktar - miktar;
						if (yeniMiktar < 0)
							throw new YetersizStokException("", stokDepo.Miktar, miktar);
						break;
					case "sayım":
					case "sayim":
						yeniMiktar = miktar; // Direktly set et
						break;
					default:
						throw new BusinessLogicException("Geçersiz işlem tipi");
				}

				// StokDepo güncelle
				await connection.ExecuteAsync(
					"UPDATE StokDepo SET Miktar = @Miktar, SonHareketTarihi = @SonHareketTarihi WHERE Id = @Id",
					new { Miktar = yeniMiktar, SonHareketTarihi = DateTime.Now, Id = stokDepo.Id }, transaction);

				transaction.Commit();
				return true;
			}
			catch
			{
				transaction.Rollback();
				throw;
			}
		}

		public async Task<Dictionary<int, int>> GetStokMiktarlarByDepoAsync(int depoId)
		{
			using var connection = new SqliteConnection(_connectionString);
			var result = await connection.QueryAsync<(int StokId, int Miktar)>(
				"SELECT StokId, Miktar FROM StokDepo WHERE DepoId = @DepoId",
				new { DepoId = depoId });

			return result.ToDictionary(x => x.StokId, x => x.Miktar);
		}
	}
}
