using Microsoft.Data.Sqlite;
using Dapper;

namespace KTSWeb.Data
{
	public static class KasaDatabaseMigration
	{
		public static async Task MigrateKasaSystemAsync(string connectionString)
		{
			using var connection = new SqliteConnection(connectionString);
			await connection.OpenAsync();

			try
			{
				// 1. Para Birimi tablosunu oluştur
				await CreateParaBirimiTableAsync(connection);

				// 2. Yeni KasaTanim tablosunu oluştur
				await CreateKasaTanimTableAsync(connection);

				// 3. Yeni KasaHareketi tablosunu oluştur
				await CreateKasaHareketiTableAsync(connection);

				// 4. Eski Kasa verilerini yeni sisteme taşı
				await MigrateOldKasaDataAsync(connection);

				// 5. Varsayılan para birimlerini ekle
				await InsertDefaultParaBirimleriAsync(connection);

				// 6. Varsayılan kasa oluştur (eğer yoksa)
				await CreateDefaultKasaAsync(connection);

				Console.WriteLine("Kasa sistemi migration tamamlandı!");
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Migration hatası: {ex.Message}");
				throw;
			}
		}

		private static async Task CreateParaBirimiTableAsync(SqliteConnection connection)
		{
			var sql = @"
                CREATE TABLE IF NOT EXISTS ParaBirimi (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Kod TEXT NOT NULL UNIQUE,
                    Ad TEXT NOT NULL,
                    Sembol TEXT,
                    Aktif BOOLEAN NOT NULL DEFAULT 1,
                    VarsayilanMi BOOLEAN NOT NULL DEFAULT 0,
                    Sira INTEGER NOT NULL DEFAULT 0,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
                );";

			await connection.ExecuteAsync(sql);
		}

		private static async Task CreateKasaTanimTableAsync(SqliteConnection connection)
		{
			var sql = @"
                CREATE TABLE IF NOT EXISTS KasaTanim (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    KasaAdi TEXT NOT NULL,
                    ParaBirimi TEXT NOT NULL DEFAULT 'TRY',
                    KasaKodu TEXT,
                    BaslangicBakiyesi DECIMAL NOT NULL DEFAULT 0,
                    MevcutBakiye DECIMAL NOT NULL DEFAULT 0,
                    KasaTuru TEXT NOT NULL DEFAULT 'Nakit',
                    BankaAdi TEXT,
                    HesapNo TEXT,
                    IBAN TEXT,
                    Aciklama TEXT,
                    Aktif BOOLEAN NOT NULL DEFAULT 1,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    GuncellemeTarihi DATETIME,
                    UNIQUE(KasaAdi)
                );";

			await connection.ExecuteAsync(sql);
		}

		private static async Task CreateKasaHareketiTableAsync(SqliteConnection connection)
		{
			var sql = @"
                CREATE TABLE IF NOT EXISTS KasaHareketi (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    KasaId INTEGER NOT NULL,
                    Tarih DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    IslemTipi TEXT NOT NULL,
                    Aciklama TEXT NOT NULL,
                    Tutar DECIMAL NOT NULL,
                    ParaBirimi TEXT NOT NULL DEFAULT 'TRY',
                    DovizKuru DECIMAL NOT NULL DEFAULT 1.00,
                    TutarTL DECIMAL NOT NULL DEFAULT 0,
                    ReferansNo TEXT,
                    BelgeNo TEXT,
                    CariId INTEGER,
                    SatisId INTEGER,
                    AlisId INTEGER,
                    HedefKasaId INTEGER,
                    TransferGrupId INTEGER,
                    Kategori TEXT,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    OlusturanKullaniciId INTEGER,
                    FOREIGN KEY (KasaId) REFERENCES KasaTanim(Id),
                    FOREIGN KEY (HedefKasaId) REFERENCES KasaTanim(Id)
                );";

			await connection.ExecuteAsync(sql);

			// Index'ler oluştur
			await connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_KasaHareketi_KasaId ON KasaHareketi(KasaId);");
			await connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_KasaHareketi_Tarih ON KasaHareketi(Tarih);");
			await connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_KasaHareketi_IslemTipi ON KasaHareketi(IslemTipi);");
			await connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS IX_KasaHareketi_ReferansNo ON KasaHareketi(ReferansNo);");
		}

		private static async Task MigrateOldKasaDataAsync(SqliteConnection connection)
		{
			// Eski Kasa tablosunun var olup olmadığını kontrol et
			var tableExists = await connection.QueryFirstOrDefaultAsync<int>(@"
                SELECT COUNT(*) FROM sqlite_master 
                WHERE type='table' AND name='Kasa'");

			if (tableExists == 0)
			{
				Console.WriteLine("Eski Kasa tablosu bulunamadı, migration atlanıyor.");
				return;
			}

			// Varsayılan kasa oluştur
			var kasaId = await connection.QueryFirstOrDefaultAsync<int?>(@"
                SELECT Id FROM KasaTanim WHERE KasaAdi = 'Ana Kasa'");

			if (kasaId == null)
			{
				kasaId = await connection.QueryFirstAsync<int>(@"
                    INSERT INTO KasaTanim (KasaAdi, ParaBirimi, KasaKodu, KasaTuru, Aktif)
                    VALUES ('Ana Kasa', 'TRY', 'K001', 'Nakit', 1);
                    SELECT last_insert_rowid();");
			}

			// Eski kasa verilerini yeni sisteme taşı
			await connection.ExecuteAsync(@"
                INSERT INTO KasaHareketi (
                    KasaId, Tarih, IslemTipi, Aciklama, Tutar, ParaBirimi, 
                    DovizKuru, TutarTL, ReferansNo, CariId, SatisId, AlisId, OlusturmaTarihi
                )
                SELECT 
                    @KasaId,
                    Tarih,
                    IslemTipi,
                    Aciklama,
                    Tutar,
                    'TRY',
                    1.00,
                    Tutar,
                    ReferansNo,
                    CariId,
                    SatisId,
                    AlisId,
                    OlusturmaTarihi
                FROM Kasa
                WHERE NOT EXISTS (
                    SELECT 1 FROM KasaHareketi 
                    WHERE ReferansNo = Kasa.ReferansNo
                )", new { KasaId = kasaId });

			// Ana kasanın bakiyesini hesapla ve güncelle
			var bakiye = await connection.QueryFirstOrDefaultAsync<decimal>(@"
                SELECT COALESCE(
                    SUM(CASE WHEN IslemTipi = 'Gelir' THEN Tutar ELSE -Tutar END), 0
                ) FROM KasaHareketi WHERE KasaId = @KasaId", new { KasaId = kasaId });

			await connection.ExecuteAsync(@"
                UPDATE KasaTanim 
                SET MevcutBakiye = @Bakiye, GuncellemeTarihi = CURRENT_TIMESTAMP
                WHERE Id = @KasaId", new { Bakiye = bakiye, KasaId = kasaId });

			Console.WriteLine($"Eski kasa verileri taşındı. Ana Kasa bakiye: {bakiye:C}");
		}

		private static async Task InsertDefaultParaBirimleriAsync(SqliteConnection connection)
		{
			var paraBirimleri = new[]
			{
				new { Kod = "TRY", Ad = "Türk Lirası", Sembol = "₺", VarsayilanMi = true, Sira = 1 },
				new { Kod = "USD", Ad = "Amerikan Doları", Sembol = "$", VarsayilanMi = false, Sira = 2 },
				new { Kod = "EUR", Ad = "Euro", Sembol = "€", VarsayilanMi = false, Sira = 3 },
				new { Kod = "GBP", Ad = "İngiliz Sterlini", Sembol = "£", VarsayilanMi = false, Sira = 4 }
			};

			foreach (var pb in paraBirimleri)
			{
				await connection.ExecuteAsync(@"
                    INSERT OR IGNORE INTO ParaBirimi (Kod, Ad, Sembol, VarsayilanMi, Sira, Aktif)
                    VALUES (@Kod, @Ad, @Sembol, @VarsayilanMi, @Sira, 1)", pb);
			}

			Console.WriteLine("Varsayılan para birimleri eklendi.");
		}

		private static async Task CreateDefaultKasaAsync(SqliteConnection connection)
		{
			var kasaCount = await connection.QueryFirstAsync<int>(
				"SELECT COUNT(*) FROM KasaTanim WHERE Aktif = 1");

			if (kasaCount == 0)
			{
				await connection.ExecuteAsync(@"
                    INSERT INTO KasaTanim (KasaAdi, ParaBirimi, KasaKodu, KasaTuru, BaslangicBakiyesi, MevcutBakiye, Aktif)
                    VALUES ('Ana Kasa', 'TRY', 'K001', 'Nakit', 0, 0, 1)");

				Console.WriteLine("Varsayılan 'Ana Kasa' oluşturuldu.");
			}
		}

		// Eski tabloları yedekle ve temizle (isteğe bağlı)
		public static async Task BackupAndCleanOldTablesAsync(string connectionString)
		{
			using var connection = new SqliteConnection(connectionString);
			await connection.OpenAsync();

			try
			{
				// Eski Kasa tablosunu yedek olarak yeniden adlandır
				await connection.ExecuteAsync(@"
                    ALTER TABLE Kasa RENAME TO Kasa_Backup_" + DateTime.Now.ToString("yyyyMMdd"));

				Console.WriteLine("Eski Kasa tablosu yedeklendi.");
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Backup işlemi başarısız: {ex.Message}");
			}
		}
	}
}