using Dapper;
using Microsoft.Data.Sqlite;
using Serilog;
using System.Linq.Expressions;
using System.Reflection;

namespace KTSWeb.Data
{
	public class DatabaseHelper
	{
		private readonly string _connectionString;

		public DatabaseHelper(string connectionString)
		{
			_connectionString = connectionString;
		}
		// 1. IRepository interface'ine eksik metodları ekleyelim



		public async Task MigrateDepoSystemAsync()
		{
			try
			{
				Log.Information("Depo sistemi migration başlatılıyor...");
				using var connection = new SqliteConnection(_connectionString);
				await connection.OpenAsync();

				// Depo tablosu
				await connection.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS Depo (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                DepoKodu TEXT NOT NULL UNIQUE,
                DepoAdi TEXT NOT NULL,
                Adres TEXT,
                Telefon TEXT,
                Sorumlu TEXT,
                Aciklama TEXT,
                Aktif INTEGER DEFAULT 1,
                OlusturmaTarihi TEXT DEFAULT CURRENT_TIMESTAMP,
                GuncellemeTarihi TEXT
            )");

				// StokDepo tablosu (Stok-Depo ilişki tablosu)
				await connection.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS StokDepo (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                StokId INTEGER NOT NULL,
                DepoId INTEGER NOT NULL,
                Miktar INTEGER DEFAULT 0,
                MinimumStok INTEGER,
                MaksimumStok INTEGER,
                RafKodu TEXT,
                SonHareketTarihi TEXT DEFAULT CURRENT_TIMESTAMP,
                FOREIGN KEY (StokId) REFERENCES Stok(Id),
                FOREIGN KEY (DepoId) REFERENCES Depo(Id),
                UNIQUE(StokId, DepoId)
            )");

				// StokFisi tablosu
				await connection.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS StokFisi (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                FisNo TEXT NOT NULL UNIQUE,
                FisTipi TEXT NOT NULL,
                Tarih TEXT NOT NULL,
                KaynakDepoId INTEGER NOT NULL,
                HedefDepoId INTEGER,
                Aciklama TEXT,
                BelgeNo TEXT,
                ReferansNo TEXT,
                Durum TEXT DEFAULT 'Taslak',
                OnayTarihi TEXT,
                OnaylayanKullaniciId INTEGER,
                OlusturmaTarihi TEXT DEFAULT CURRENT_TIMESTAMP,
                OlusturanKullaniciId INTEGER,
                GuncellemeTarihi TEXT,
                ToplamKalem INTEGER DEFAULT 0,
                ToplamMiktar INTEGER DEFAULT 0,
                ToplamTutar REAL DEFAULT 0,
                FOREIGN KEY (KaynakDepoId) REFERENCES Depo(Id),
                FOREIGN KEY (HedefDepoId) REFERENCES Depo(Id)
            )");

				// StokFisiDetay tablosu
				await connection.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS StokFisiDetay (
                Id INTEGER PRIMARY KEY AUTOINCREMENT,
                StokFisiId INTEGER NOT NULL,
                StokId INTEGER NOT NULL,
                Miktar INTEGER NOT NULL,
                BirimFiyat REAL DEFAULT 0,
                ToplamTutar REAL DEFAULT 0,
                Aciklama TEXT,
                SayimOncesiMiktar INTEGER,
                SayimSonrasiMiktar INTEGER,
                FarkMiktar INTEGER,
                SeriNo TEXT,
                LotNo TEXT,
                SonKullanmaTarihi TEXT,
                SiraNo INTEGER DEFAULT 1,
                FOREIGN KEY (StokFisiId) REFERENCES StokFisi(Id),
                FOREIGN KEY (StokId) REFERENCES Stok(Id)
            )");

				// İndeksler
				await connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_stokdepo_stok ON StokDepo(StokId)");
				await connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_stokdepo_depo ON StokDepo(DepoId)");
				await connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_stokfisi_tarih ON StokFisi(Tarih)");
				await connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_stokfisi_depo ON StokFisi(KaynakDepoId)");
				await connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_stokfisidetay_fis ON StokFisiDetay(StokFisiId)");
				await connection.ExecuteAsync("CREATE INDEX IF NOT EXISTS idx_stokfisidetay_stok ON StokFisiDetay(StokId)");

				// Varsayılan Ana Depo oluştur
				await connection.ExecuteAsync(@"
            INSERT OR IGNORE INTO Depo (DepoKodu, DepoAdi, Aciklama, Aktif, OlusturmaTarihi)
            VALUES ('DEP001', 'Ana Depo', 'Sistem varsayılan deposu', 1, datetime('now'))");

				// Mevcut stokların Ana Depo'ya atanması
				await connection.ExecuteAsync(@"
            INSERT INTO StokDepo (StokId, DepoId, Miktar, SonHareketTarihi)
            SELECT s.Id, 1 as DepoId, s.MevcutMiktar, datetime('now')
            FROM Stok s
            WHERE NOT EXISTS (
                SELECT 1 FROM StokDepo sd 
                WHERE sd.StokId = s.Id AND sd.DepoId = 1
            )");

				Log.Information("Depo sistemi migration tamamlandı");
			}
			catch (Exception ex)
			{
				Log.Error(ex, "Depo sistemi migration hatası");
				throw;
			}
		}

		public async Task MigrateStokFisiSystemAsync()
		{
			try
			{
				Log.Information("Stok fişi sistemi migration başlatılıyor...");
				using var connection = new SqliteConnection(_connectionString);
				await connection.OpenAsync();

				// Bu metodlar zaten MigrateDepoSystemAsync içinde oluşturuluyor
				// Ancak ek kontroller ve örnek veriler eklenebilir

				// Örnek stok giriş fişi oluştur (eğer hiç fiş yoksa)
				var fisCount = await connection.QuerySingleAsync<int>("SELECT COUNT(*) FROM StokFisi");
				if (fisCount == 0)
				{
					Log.Information("Örnek stok fişi oluşturuluyor...");

					await connection.ExecuteAsync(@"
                INSERT INTO StokFisi (FisNo, FisTipi, Tarih, KaynakDepoId, Aciklama, Durum, OlusturmaTarihi)
                VALUES ('GRS000001', 'Giriş', datetime('now'), 1, 'Başlangıç stok fişi', 'Onaylandı', datetime('now'))");
				}

				// Stok fiş numarası sequence tablosu (isteğe bağlı)
				await connection.ExecuteAsync(@"
            CREATE TABLE IF NOT EXISTS StokFisSequence (
                FisTipi TEXT PRIMARY KEY,
                SonNumara INTEGER DEFAULT 0
            )");

				// Varsayılan sequence'ları
				var fisTipleri = new[] { "Giriş", "Çıkış", "Transfer", "Sayım", "Düzeltme", "Fire", "İade" };
				foreach (var fisTipi in fisTipleri)
				{
					await connection.ExecuteAsync(@"
                INSERT OR IGNORE INTO StokFisSequence (FisTipi, SonNumara)
                VALUES (@FisTipi, 0)", new { FisTipi = fisTipi });
				}

				Log.Information("Stok fişi sistemi migration tamamlandı");
			}
			catch (Exception ex)
			{
				Log.Error(ex, "Stok fişi sistemi migration hatası");
				throw;
			}
		}


		public async Task MigrateCommunicationSystemAsync()
			{
				using var connection = new SqliteConnection(_connectionString);
				await connection.OpenAsync();

				// Mail Ayarları tablosu
				await connection.ExecuteAsync(@"
                CREATE TABLE IF NOT EXISTS MailAyarlari (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    ProfilAdi TEXT NOT NULL,
                    SmtpSunucu TEXT NOT NULL,
                    SmtpPort INTEGER NOT NULL DEFAULT 587,
                    EmailAdresi TEXT NOT NULL,
                    Sifre TEXT NOT NULL,
                    GonderenAdi TEXT,
                    SslKullan BOOLEAN NOT NULL DEFAULT 1,
                    VarsayilanMi BOOLEAN NOT NULL DEFAULT 0,
                    Aktif BOOLEAN NOT NULL DEFAULT 1,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    GuncellemeTarihi DATETIME
                );");

				// SMS Ayarları tablosu
				await connection.ExecuteAsync(@"
                CREATE TABLE IF NOT EXISTS SmsAyarlari (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SaglaciAdi TEXT NOT NULL,
                    ApiUrl TEXT,
                    KullaniciAdi TEXT NOT NULL,
                    Sifre TEXT NOT NULL,
                    ApiAnahtari TEXT,
                    Baslik TEXT,
                    VarsayilanMi BOOLEAN NOT NULL DEFAULT 0,
                    Aktif BOOLEAN NOT NULL DEFAULT 1,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    GuncellemeTarihi DATETIME
                );");

				// Mail Geçmişi tablosu
				await connection.ExecuteAsync(@"
                CREATE TABLE IF NOT EXISTS MailGecmisi (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    AliciEmail TEXT NOT NULL,
                    AliciAdi TEXT,
                    Konu TEXT NOT NULL,
                    Icerik TEXT NOT NULL,
                    EkDosyalar TEXT,
                    Durum TEXT NOT NULL DEFAULT 'Beklemede',
                    HataMesaji TEXT,
                    GonderimTarihi DATETIME,
                    CariId INTEGER,
                    KampanyaId INTEGER,
                    MailTuru TEXT NOT NULL DEFAULT 'Genel',
                    GonderenKullaniciId INTEGER NOT NULL DEFAULT 1,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
                );");

				// SMS Geçmişi tablosu
				await connection.ExecuteAsync(@"
                CREATE TABLE IF NOT EXISTS SmsGecmisi (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    TelefonNo TEXT NOT NULL,
                    AliciAdi TEXT,
                    Mesaj TEXT NOT NULL,
                    Durum TEXT NOT NULL DEFAULT 'Beklemede',
                    HataMesaji TEXT,
                    GonderimTarihi DATETIME,
                    CariId INTEGER,
                    KampanyaId INTEGER,
                    SmsTuru TEXT NOT NULL DEFAULT 'Genel',
                    GonderenKullaniciId INTEGER NOT NULL DEFAULT 1,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
                );");

				// Mail Şablonları tablosu
				await connection.ExecuteAsync(@"
                CREATE TABLE IF NOT EXISTS MailSablonu (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SablonAdi TEXT NOT NULL,
                    Konu TEXT,
                    HtmlIcerik TEXT NOT NULL,
                    TextIcerik TEXT,
                    Kategori TEXT NOT NULL DEFAULT 'Genel',
                    Degiskenler TEXT,
                    VarsayilanMi BOOLEAN NOT NULL DEFAULT 0,
                    Aktif BOOLEAN NOT NULL DEFAULT 1,
                    OlusturanKullaniciId INTEGER NOT NULL DEFAULT 1,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    GuncellemeTarihi DATETIME
                );");

				// SMS Şablonları tablosu
				await connection.ExecuteAsync(@"
                CREATE TABLE IF NOT EXISTS SmsSablonu (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SablonAdi TEXT NOT NULL,
                    Icerik TEXT NOT NULL,
                    Kategori TEXT NOT NULL DEFAULT 'Genel',
                    Degiskenler TEXT,
                    VarsayilanMi BOOLEAN NOT NULL DEFAULT 0,
                    Aktif BOOLEAN NOT NULL DEFAULT 1,
                    OlusturanKullaniciId INTEGER NOT NULL DEFAULT 1,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    GuncellemeTarihi DATETIME
                );");

				// Kampanya tablosu
				await connection.ExecuteAsync(@"
                CREATE TABLE IF NOT EXISTS Kampanya (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    KampanyaAdi TEXT NOT NULL,
                    Turu TEXT NOT NULL DEFAULT 'Email',
                    Durumu TEXT NOT NULL DEFAULT 'Taslak',
                    Konu TEXT,
                    Icerik TEXT NOT NULL,
                    GonderimTarihi DATETIME,
                    BaslangicTarihi DATETIME,
                    HedefCariSayisi INTEGER,
                    GonderilenSayisi INTEGER DEFAULT 0,
                    BasariliSayisi INTEGER DEFAULT 0,
                    HataliSayisi INTEGER DEFAULT 0,
                    HedefFiltresi TEXT,
                    OlusturanKullaniciId INTEGER NOT NULL DEFAULT 1,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    GuncellemeTarihi DATETIME
                );");
			}

			public async Task MigrateAjandaSystemAsync()
			{
				using var connection = new SqliteConnection(_connectionString);
				await connection.OpenAsync();

				// Ajanda tablosu
				await connection.ExecuteAsync(@"
                CREATE TABLE IF NOT EXISTS Ajanda (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Baslik TEXT NOT NULL,
                    Aciklama TEXT,
                    BaslangicTarihi DATETIME NOT NULL,
                    BitisTarihi DATETIME,
                    Turu TEXT NOT NULL DEFAULT 'Görev',
                    Durumu TEXT NOT NULL DEFAULT 'Beklemde',
                    Onceligi TEXT NOT NULL DEFAULT 'Normal',
                    Renk TEXT NOT NULL DEFAULT '#3B82F6',
                    TamGunMu BOOLEAN NOT NULL DEFAULT 0,
                    HatirlaticiVarMi BOOLEAN NOT NULL DEFAULT 0,
                    HatirlaticiDakika INTEGER DEFAULT 15,
                    CariId INTEGER,
                    SatisId INTEGER,
                    Konum TEXT,
                    Notlar TEXT,
                    OlusturanKullaniciId INTEGER NOT NULL DEFAULT 1,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    GuncellemeTarihi DATETIME
                );");

				// Ajanda Hatırlatıcı tablosu
				await connection.ExecuteAsync(@"
                CREATE TABLE IF NOT EXISTS AjandaHatirlatici (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    AjandaId INTEGER NOT NULL,
                    HatirlatmaTarihi DATETIME NOT NULL,
                    HatirlatmaTuru TEXT NOT NULL DEFAULT 'Email',
                    Mesaj TEXT NOT NULL,
                    GonderildiMi BOOLEAN NOT NULL DEFAULT 0,
                    GonderimTarihi DATETIME,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    FOREIGN KEY (AjandaId) REFERENCES Ajanda(Id)
                );");

				// Index'ler oluştur
				await connection.ExecuteAsync(@"
                CREATE INDEX IF NOT EXISTS IX_Ajanda_BaslangicTarihi ON Ajanda(BaslangicTarihi);
                CREATE INDEX IF NOT EXISTS IX_Ajanda_Turu ON Ajanda(Turu);
                CREATE INDEX IF NOT EXISTS IX_Ajanda_Durumu ON Ajanda(Durumu);
                CREATE INDEX IF NOT EXISTS IX_AjandaHatirlatici_HatirlatmaTarihi ON AjandaHatirlatici(HatirlatmaTarihi);
            ");
			}

			public async Task MigrateToNewKasaSystemAsync()
		{
			await KasaDatabaseMigration.MigrateKasaSystemAsync(_connectionString);
		}

		
			public static async Task MigrateStokFisleriSystemAsync(string connectionString)
			{
				using var connection = new SqliteConnection(connectionString);
				await connection.OpenAsync();

				try
				{
					// 1. Depo tablosunu oluştur
					await CreateDepoTableAsync(connection);

					// 2. StokFisi tablosunu oluştur
					await CreateStokFisiTableAsync(connection);

					// 3. StokFisiDetay tablosunu oluştur
					await CreateStokFisiDetayTableAsync(connection);

					// 4. StokDepoHareketi tablosunu oluştur
					await CreateStokDepoHareketiTableAsync(connection);

					// 5. StokSayimSablonu tablosunu oluştur
					await CreateStokSayimSablonuTableAsync(connection);

					// 6. DepoStokDurumu view'ını oluştur
					await CreateDepoStokDurumuViewAsync(connection);

					// 7. Varsayılan depoyu oluştur
					await CreateDefaultDepoAsync(connection);

					// 8. Mevcut stokları ana depoya aktar
					await MigrateExistingStocksToDepoAsync(connection);

					// 9. Index'leri oluştur
					await CreateIndexesAsync(connection);

					Console.WriteLine("Stok Fişleri sistemi migration tamamlandı!");
				}
				catch (Exception ex)
				{
					Console.WriteLine($"Stok Fişleri Migration hatası: {ex.Message}");
					throw;
				}
			}

			private static async Task CreateDepoTableAsync(SqliteConnection connection)
			{
				var sql = @"
                CREATE TABLE IF NOT EXISTS Depo (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    DepoAdi TEXT NOT NULL,
                    DepoKodu TEXT UNIQUE,
                    Adres TEXT,
                    Sorumlusu TEXT,
                    Telefon TEXT,
                    Aktif BOOLEAN NOT NULL DEFAULT 1,
                    AnaDepoMu BOOLEAN NOT NULL DEFAULT 0,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP
                );";

				await connection.ExecuteAsync(sql);
			}

			private static async Task CreateStokFisiTableAsync(SqliteConnection connection)
			{
				var sql = @"
                CREATE TABLE IF NOT EXISTS StokFisi (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    FisNo TEXT NOT NULL UNIQUE,
                    FisTuru TEXT NOT NULL, -- Giriş, Çıkış, Transfer, Sayım, Üretim, Fire
                    FisTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    DepoId INTEGER NOT NULL,
                    HedefDepoId INTEGER NULL, -- Transfer işlemleri için
                    Aciklama TEXT,
                    ReferansNo TEXT,
                    Durumu TEXT NOT NULL DEFAULT 'Taslak', -- Taslak, Onaylandı, İptal
                    OnayTarihi DATETIME NULL,
                    OnaylayanKullaniciId INTEGER NULL,
                    ToplamTutar DECIMAL NOT NULL DEFAULT 0,
                    ParaBirimi TEXT NOT NULL DEFAULT 'TRY',
                    CariId INTEGER NULL, -- Tedarikçi/Müşteri
                    OlusturanKullaniciId INTEGER NOT NULL,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    GuncellemeTarihi DATETIME NULL,
                    FOREIGN KEY (DepoId) REFERENCES Depo(Id),
                    FOREIGN KEY (HedefDepoId) REFERENCES Depo(Id),
                    FOREIGN KEY (CariId) REFERENCES Cari(Id)
                );";

				await connection.ExecuteAsync(sql);
			}

			private static async Task CreateStokFisiDetayTableAsync(SqliteConnection connection)
			{
				var sql = @"
                CREATE TABLE IF NOT EXISTS StokFisiDetay (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    StokFisiId INTEGER NOT NULL,
                    StokId INTEGER NOT NULL,
                    Miktar DECIMAL NOT NULL,
                    Birimi TEXT NOT NULL DEFAULT 'Adet',
                    BirimFiyat DECIMAL NOT NULL DEFAULT 0,
                    ToplamTutar DECIMAL NOT NULL DEFAULT 0,
                    Aciklama TEXT,
                    SayilanMiktar DECIMAL NULL, -- Sayım fişi için
                    FarkMiktar DECIMAL NULL, -- Sayım fişi için
                    SeriNo TEXT,
                    LotNo TEXT,
                    SonKullanmaTarihi DATETIME NULL,
                    Sira INTEGER NOT NULL DEFAULT 1,
                    FOREIGN KEY (StokFisiId) REFERENCES StokFisi(Id) ON DELETE CASCADE,
                    FOREIGN KEY (StokId) REFERENCES Stok(Id)
                );";

				await connection.ExecuteAsync(sql);
			}

			private static async Task CreateStokDepoHareketiTableAsync(SqliteConnection connection)
			{
				var sql = @"
                CREATE TABLE IF NOT EXISTS StokDepoHareketi (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    StokId INTEGER NOT NULL,
                    DepoId INTEGER NOT NULL,
                    HareketTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    HareketTuru TEXT NOT NULL, -- Giriş, Çıkış, Transfer-Giriş, Transfer-Çıkış
                    Miktar DECIMAL NOT NULL,
                    OncekiMiktar DECIMAL NOT NULL DEFAULT 0,
                    YeniMiktar DECIMAL NOT NULL DEFAULT 0,
                    BirimFiyat DECIMAL NOT NULL DEFAULT 0,
                    ParaBirimi TEXT NOT NULL DEFAULT 'TRY',
                    KaynakTuru TEXT NOT NULL, -- StokFisi, Satis, Alis, Manuel
                    KaynakId INTEGER NOT NULL,
                    Aciklama TEXT,
                    ReferansNo TEXT,
                    SeriNo TEXT,
                    LotNo TEXT,
                    OlusturanKullaniciId INTEGER NOT NULL,
                    FOREIGN KEY (StokId) REFERENCES Stok(Id),
                    FOREIGN KEY (DepoId) REFERENCES Depo(Id)
                );";

				await connection.ExecuteAsync(sql);
			}

			private static async Task CreateStokSayimSablonuTableAsync(SqliteConnection connection)
			{
				var sql = @"
                CREATE TABLE IF NOT EXISTS StokSayimSablonu (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SablonAdi TEXT NOT NULL,
                    DepoId INTEGER NOT NULL,
                    KriterFiltresi TEXT, -- JSON format
                    TumStoklar BOOLEAN NOT NULL DEFAULT 0,
                    AktifStoklar BOOLEAN NOT NULL DEFAULT 1,
                    SifirStokluDahil BOOLEAN NOT NULL DEFAULT 0,
                    OlusturmaTarihi DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                    OlusturanKullaniciId INTEGER NOT NULL,
                    FOREIGN KEY (DepoId) REFERENCES Depo(Id)
                );";

				await connection.ExecuteAsync(sql);
			}

			private static async Task CreateDepoStokDurumuViewAsync(SqliteConnection connection)
			{
				var sql = @"
                CREATE VIEW IF NOT EXISTS DepoStokDurumu AS
                SELECT 
                    s.Id as StokId,
                    d.Id as DepoId,
                    s.StokKodu,
                    s.StokAdi,
                    d.DepoAdi,
                    COALESCE(
                        (SELECT SUM(
                            CASE 
                                WHEN sdh.HareketTuru IN ('Giriş', 'Transfer-Giriş') THEN sdh.Miktar
                                WHEN sdh.HareketTuru IN ('Çıkış', 'Transfer-Çıkış') THEN -sdh.Miktar
                                ELSE 0
                            END
                        ) FROM StokDepoHareketi sdh 
                        WHERE sdh.StokId = s.Id AND sdh.DepoId = d.Id), 0
                    ) as MevcutMiktar,
                    s.MinimumStok,
                    s.MaksimumStok,
                    s.Birimi,
                    s.AlisFiyati as SonAlisFiyati,
                    s.SatisFiyati as SonSatisFiyati,
                    (SELECT MAX(sdh.HareketTarihi) FROM StokDepoHareketi sdh 
                     WHERE sdh.StokId = s.Id AND sdh.DepoId = d.Id) as SonHareketTarihi
                FROM Stok s
                CROSS JOIN Depo d
                WHERE s.Aktif = 1 AND d.Aktif = 1;";

				await connection.ExecuteAsync(sql);
			}

			private static async Task CreateDefaultDepoAsync(SqliteConnection connection)
			{
				var existingDepo = await connection.QueryFirstOrDefaultAsync<int>(
					"SELECT COUNT(*) FROM Depo WHERE AnaDepoMu = 1");

				if (existingDepo == 0)
				{
					await connection.ExecuteAsync(@"
                    INSERT INTO Depo (DepoAdi, DepoKodu, AnaDepoMu, Aktif, Adres)
                    VALUES ('Ana Depo', 'ANA001', 1, 1, 'Merkez Depo');");
				}
			}

			private static async Task MigrateExistingStocksToDepoAsync(SqliteConnection connection)
			{
				// Mevcut stokları ana depoya aktar
				var anaDepoId = await connection.QueryFirstOrDefaultAsync<int>(
					"SELECT Id FROM Depo WHERE AnaDepoMu = 1 LIMIT 1");

				if (anaDepoId > 0)
				{
					// Mevcut stoklar için stok hareket kaydı oluştur
					await connection.ExecuteAsync(@"
                    INSERT INTO StokDepoHareketi 
                    (StokId, DepoId, HareketTarihi, HareketTuru, Miktar, OncekiMiktar, YeniMiktar, 
                     KaynakTuru, KaynakId, Aciklama, OlusturanKullaniciId)
                    SELECT 
                        s.Id,
                        @depoId,
                        CURRENT_TIMESTAMP,
                        'Giriş',
                        s.MevcutMiktar,
                        0,
                        s.MevcutMiktar,
                        'Manuel',
                        0,
                        'Sistem migration - mevcut stok aktarımı',
                        1
                    FROM Stok s 
                    WHERE s.MevcutMiktar > 0 
                    AND NOT EXISTS (
                        SELECT 1 FROM StokDepoHareketi sdh 
                        WHERE sdh.StokId = s.Id AND sdh.DepoId = @depoId
                    )", new { depoId = anaDepoId });
				}
			}

			private static async Task CreateIndexesAsync(SqliteConnection connection)
			{
				var indexes = new[]
				{
				"CREATE INDEX IF NOT EXISTS IX_StokFisi_FisNo ON StokFisi(FisNo)",
				"CREATE INDEX IF NOT EXISTS IX_StokFisi_FisTuru ON StokFisi(FisTuru)",
				"CREATE INDEX IF NOT EXISTS IX_StokFisi_FisTarihi ON StokFisi(FisTarihi)",
				"CREATE INDEX IF NOT EXISTS IX_StokFisi_Durumu ON StokFisi(Durumu)",
				"CREATE INDEX IF NOT EXISTS IX_StokFisi_DepoId ON StokFisi(DepoId)",
				"CREATE INDEX IF NOT EXISTS IX_StokFisiDetay_StokFisiId ON StokFisiDetay(StokFisiId)",
				"CREATE INDEX IF NOT EXISTS IX_StokFisiDetay_StokId ON StokFisiDetay(StokId)",
				"CREATE INDEX IF NOT EXISTS IX_StokDepoHareketi_StokId ON StokDepoHareketi(StokId)",
				"CREATE INDEX IF NOT EXISTS IX_StokDepoHareketi_DepoId ON StokDepoHareketi(DepoId)",
				"CREATE INDEX IF NOT EXISTS IX_StokDepoHareketi_HareketTarihi ON StokDepoHareketi(HareketTarihi)",
				"CREATE INDEX IF NOT EXISTS IX_StokDepoHareketi_KaynakTuru ON StokDepoHareketi(KaynakTuru)",
				"CREATE INDEX IF NOT EXISTS IX_Depo_DepoKodu ON Depo(DepoKodu)",
				"CREATE INDEX IF NOT EXISTS IX_Depo_Aktif ON Depo(Aktif)"
			};

				foreach (var index in indexes)
				{
					await connection.ExecuteAsync(index);
				}
			}
		

		public void InitializeDatabase()
		{
			using var connection = new SqliteConnection(_connectionString);
			connection.Open();

			CreateUserTables();


			var createStokKategoriTable = @"
    CREATE TABLE IF NOT EXISTS StokKategori (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        KategoriAdi TEXT NOT NULL,
        KategoriKodu TEXT UNIQUE,
        Aciklama TEXT,
        Renk TEXT DEFAULT '#3B82F6',
        Ikon TEXT DEFAULT 'bi-box',
        UstKategoriId INTEGER,
        Aktif BOOLEAN DEFAULT 1,
        OlusturmaTarihi DATETIME DEFAULT CURRENT_TIMESTAMP,
        FOREIGN KEY (UstKategoriId) REFERENCES StokKategori(Id)
    )";

			var updateStokTable = @"
    ALTER TABLE Stok ADD COLUMN KategoriId INTEGER;
    ALTER TABLE Stok ADD COLUMN StokResmi TEXT;
    ALTER TABLE Stok ADD COLUMN Marka TEXT;
    ALTER TABLE Stok ADD COLUMN Model TEXT;
    ALTER TABLE Stok ADD COLUMN RafKodu TEXT;
    ALTER TABLE Stok ADD COLUMN Agirlik DECIMAL(10,3) DEFAULT 0;
    ALTER TABLE Stok ADD COLUMN Boyutlar TEXT;
    ALTER TABLE Stok ADD COLUMN SonKullanmaTarihi DATETIME;
    ALTER TABLE Stok ADD COLUMN SeriNo TEXT;
    ALTER TABLE Stok ADD COLUMN MaksimumStok INTEGER DEFAULT 0;
    ALTER TABLE Stok ADD COLUMN TakipEt BOOLEAN DEFAULT 1;
    ALTER TABLE Stok ADD COLUMN GuncellemeTarihi DATETIME;
";

			try
			{
				connection.Execute(createStokKategoriTable);
				connection.Execute(updateStokTable);

				// İndeksler oluştur
				connection.Execute("CREATE INDEX IF NOT EXISTS IX_Stok_Kategori ON Stok(KategoriId)");
				connection.Execute("CREATE INDEX IF NOT EXISTS IX_Stok_Barkod ON Stok(Barkod)");
				connection.Execute("CREATE INDEX IF NOT EXISTS IX_StokKategori_Ust ON StokKategori(UstKategoriId)");
			}
			catch
			{
				// Sütunlar zaten varsa hata almayalım
			}



			var createAyarTable = @"
    CREATE TABLE IF NOT EXISTS Ayar (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        Anahtar TEXT NOT NULL UNIQUE,
        Deger TEXT,
        Aciklama TEXT,
        Kategori TEXT DEFAULT 'Genel',
        Tip TEXT DEFAULT 'text',
        GuncellemeTarihi DATETIME DEFAULT CURRENT_TIMESTAMP,
        Aktif BOOLEAN DEFAULT 1
    )";

			connection.Execute(createAyarTable);

			// Index oluştur
			connection.Execute("CREATE INDEX IF NOT EXISTS IX_Ayar_Kategori ON Ayar(Kategori)");
			connection.Execute("CREATE INDEX IF NOT EXISTS IX_Ayar_Anahtar ON Ayar(Anahtar)");




			var createDovizKuruTable = @"
    CREATE TABLE IF NOT EXISTS DovizKuru (
        Id INTEGER PRIMARY KEY AUTOINCREMENT,
        DovizKodu TEXT NOT NULL,
        DovizAdi TEXT NOT NULL,
        AlisFiyati DECIMAL(18,6) NOT NULL,
        SatisFiyati DECIMAL(18,6) NOT NULL,
        Tarih DATETIME NOT NULL,
        OlusturmaTarihi DATETIME DEFAULT CURRENT_TIMESTAMP,
        Aktif BOOLEAN DEFAULT 1
    )";

			connection.Execute(createDovizKuruTable);

			// Index oluştur
			connection.Execute("CREATE INDEX IF NOT EXISTS IX_DovizKuru_Kod_Tarih ON DovizKuru(DovizKodu, Tarih)");




			var createStokTable = @"
                CREATE TABLE IF NOT EXISTS Stok (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    StokKodu TEXT NOT NULL UNIQUE,
                    StokAdi TEXT NOT NULL,
                    Barkod TEXT,
                    Birimi TEXT,
                    AlisFiyati DECIMAL(18,2) DEFAULT 0,
                    SatisFiyati DECIMAL(18,2) DEFAULT 0,
                    KdvOrani DECIMAL(5,2) DEFAULT 18,
                    MevcutMiktar INTEGER DEFAULT 0,
                    MinimumStok INTEGER DEFAULT 0,
                    Aciklama TEXT,
                    Aktif BOOLEAN DEFAULT 1,
                    OlusturmaTarihi DATETIME DEFAULT CURRENT_TIMESTAMP
                )";

			var createCariTable = @"
                CREATE TABLE IF NOT EXISTS Cari (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    CariKodu TEXT NOT NULL UNIQUE,
                    CariAdi TEXT NOT NULL,
                    CariTipi TEXT NOT NULL,
                    VergiNo TEXT,
                    Telefon TEXT,
                    Email TEXT,
                    Adres TEXT,
                    Bakiye DECIMAL(18,2) DEFAULT 0,
                    KrediLimiti DECIMAL(18,2) DEFAULT 0,
                    Aktif BOOLEAN DEFAULT 1,
                    OlusturmaTarihi DATETIME DEFAULT CURRENT_TIMESTAMP
                )";

			var createSatisTable = @"
                CREATE TABLE IF NOT EXISTS Satis (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SatisNo TEXT NOT NULL UNIQUE,
                    SatisTarihi DATETIME NOT NULL,
                    CariId INTEGER,
                    SatisTipi TEXT NOT NULL,
                    AraToplam DECIMAL(18,2) DEFAULT 0,
                    KdvToplami DECIMAL(18,2) DEFAULT 0,
                    GenelToplam DECIMAL(18,2) DEFAULT 0,
                    OdenenTutar DECIMAL(18,2) DEFAULT 0,
                    KalanTutar DECIMAL(18,2) DEFAULT 0,
                    OdemeTipi TEXT,
                    Aciklama TEXT,
                    FaturaKesildi BOOLEAN DEFAULT 0,
                    OlusturmaTarihi DATETIME DEFAULT CURRENT_TIMESTAMP,
                    FOREIGN KEY (CariId) REFERENCES Cari(Id)
                )";

			var createSatisDetayTable = @"
                CREATE TABLE IF NOT EXISTS SatisDetay (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    SatisId INTEGER NOT NULL,
                    StokId INTEGER NOT NULL,
                    Miktar INTEGER NOT NULL,
                    BirimFiyat DECIMAL(18,2) NOT NULL,
                    KdvOrani DECIMAL(5,2) NOT NULL,
                    Tutar DECIMAL(18,2) NOT NULL,
                    KdvTutari DECIMAL(18,2) NOT NULL,
                    ToplamTutar DECIMAL(18,2) NOT NULL,
                    FOREIGN KEY (SatisId) REFERENCES Satis(Id),
                    FOREIGN KEY (StokId) REFERENCES Stok(Id)
                )";

			var createKasaTable = @"
                CREATE TABLE IF NOT EXISTS Kasa (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Tarih DATETIME NOT NULL,
                    IslemTipi TEXT NOT NULL,
                    Aciklama TEXT NOT NULL,
                    Tutar DECIMAL(18,2) NOT NULL,
                    ReferansNo TEXT,
                    CariId INTEGER,
                    SatisId INTEGER,
                    AlisId INTEGER,
                    OlusturmaTarihi DATETIME DEFAULT CURRENT_TIMESTAMP,
                    FOREIGN KEY (CariId) REFERENCES Cari(Id),
                    FOREIGN KEY (SatisId) REFERENCES Satis(Id)
                )";

			connection.Execute(createStokTable);
			connection.Execute(createCariTable);
			connection.Execute(createSatisTable);
			connection.Execute(createSatisDetayTable);
			connection.Execute(createKasaTable);
		}
	

    public void CreateUserTables()
		{
			using var connection = new SqliteConnection(_connectionString);
			connection.Open();

			// Role tablosu
			var createRoleTable = @"
        CREATE TABLE IF NOT EXISTS Role (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            RoleName TEXT NOT NULL UNIQUE,
            Description TEXT,
            Color TEXT DEFAULT '#3B82F6',
            Icon TEXT DEFAULT 'bi-person',
            IsActive BOOLEAN DEFAULT 1,
            CreatedDate DATETIME DEFAULT CURRENT_TIMESTAMP,
            Permissions TEXT DEFAULT '{}'
        )";

			// User tablosu
			var createUserTable = @"
        CREATE TABLE IF NOT EXISTS User (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            UserName TEXT NOT NULL UNIQUE,
            Email TEXT NOT NULL UNIQUE,
            PasswordHash TEXT NOT NULL,
            FirstName TEXT NOT NULL,
            LastName TEXT NOT NULL,
            Phone TEXT,
            ProfileImage TEXT,
            RoleId INTEGER NOT NULL,
            IsActive BOOLEAN DEFAULT 1,
            IsEmailConfirmed BOOLEAN DEFAULT 0,
            LastLoginDate DATETIME,
            LastLoginIP TEXT,
            CreatedDate DATETIME DEFAULT CURRENT_TIMESTAMP,
            UpdatedDate DATETIME,
            CreatedBy INTEGER,
            UpdatedBy INTEGER,
            FOREIGN KEY (RoleId) REFERENCES Role(Id),
            FOREIGN KEY (CreatedBy) REFERENCES User(Id),
            FOREIGN KEY (UpdatedBy) REFERENCES User(Id)
        )";

			try
			{
				connection.Execute(createRoleTable);
				connection.Execute(createUserTable);

				// İndeksler oluştur
				connection.Execute("CREATE INDEX IF NOT EXISTS IX_User_UserName ON User(UserName)");
				connection.Execute("CREATE INDEX IF NOT EXISTS IX_User_Email ON User(Email)");
				connection.Execute("CREATE INDEX IF NOT EXISTS IX_User_RoleId ON User(RoleId)");
				connection.Execute("CREATE INDEX IF NOT EXISTS IX_Role_RoleName ON Role(RoleName)");

				// Varsayılan rolleri oluştur
				CreateDefaultRoles(connection);

				// Varsayılan admin kullanıcısını oluştur
				CreateDefaultAdmin(connection);

				//_logger?.LogInformation("Kullanıcı tabloları başarıyla oluşturuldu");
			}
			catch (Exception ex)
			{
				//_logger?.LogError(ex, "Kullanıcı tabloları oluşturulurken hata");
				throw;
			}
		}

		private void CreateDefaultRoles(SqliteConnection connection)
		{
			// Admin rolü
			var adminPermissions = new
			{
				Stok = new { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true, CanExport = true },
				Cari = new { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true, CanExport = true },
				Satis = new { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true, CanExport = true },
				Alis = new { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true, CanExport = true },
				Kasa = new { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true, CanExport = true },
				Raporlar = new { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true, CanExport = true },
				Ayarlar = new { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true, CanExport = true },
				Kullanicilar = new { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true, CanExport = true },
				Doviz = new { CanView = true, CanCreate = true, CanEdit = true, CanDelete = true, CanExport = true }
			};

			var adminPermissionsJson = System.Text.Json.JsonSerializer.Serialize(adminPermissions);

			// Satış temsilcisi rolü
			var salesPermissions = new
			{
				Stok = new { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false, CanExport = true },
				Cari = new { CanView = true, CanCreate = true, CanEdit = true, CanDelete = false, CanExport = true },
				Satis = new { CanView = true, CanCreate = true, CanEdit = true, CanDelete = false, CanExport = true },
				Alis = new { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false, CanExport = false },
				Kasa = new { CanView = true, CanCreate = true, CanEdit = false, CanDelete = false, CanExport = true },
				Raporlar = new { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false, CanExport = true },
				Ayarlar = new { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false, CanExport = false },
				Kullanicilar = new { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false, CanExport = false },
				Doviz = new { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false, CanExport = false }
			};

			var salesPermissionsJson = System.Text.Json.JsonSerializer.Serialize(salesPermissions);

			// Muhasebe rolü
			var accountingPermissions = new
			{
				Stok = new { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false, CanExport = true },
				Cari = new { CanView = true, CanCreate = true, CanEdit = true, CanDelete = false, CanExport = true },
				Satis = new { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false, CanExport = true },
				Alis = new { CanView = true, CanCreate = true, CanEdit = true, CanDelete = false, CanExport = true },
				Kasa = new { CanView = true, CanCreate = true, CanEdit = true, CanDelete = false, CanExport = true },
				Raporlar = new { CanView = true, CanCreate = true, CanEdit = false, CanDelete = false, CanExport = true },
				Ayarlar = new { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false, CanExport = false },
				Kullanicilar = new { CanView = false, CanCreate = false, CanEdit = false, CanDelete = false, CanExport = false },
				Doviz = new { CanView = true, CanCreate = false, CanEdit = false, CanDelete = false, CanExport = false }
			};

			var accountingPermissionsJson = System.Text.Json.JsonSerializer.Serialize(accountingPermissions);

			var roles = new[]
			{
		new { RoleName = "Yönetici", Description = "Tüm yetkilere sahip yönetici rolü", Color = "#DC2626", Icon = "bi-shield", Permissions = adminPermissionsJson },
		new { RoleName = "Satış Temsilcisi", Description = "Satış işlemlerini yönetebilir", Color = "#059669", Icon = "bi-cart", Permissions = salesPermissionsJson },
		new { RoleName = "Muhasebe", Description = "Mali işlemleri yönetebilir", Color = "#7C3AED", Icon = "bi-calculator", Permissions = accountingPermissionsJson }
	};

			foreach (var role in roles)
			{
				var existingRole = connection.QueryFirstOrDefault(
					"SELECT Id FROM Role WHERE RoleName = @RoleName", role);

				if (existingRole == null)
				{
					connection.Execute(@"
                INSERT INTO Role (RoleName, Description, Color, Icon, Permissions, IsActive, CreatedDate)
                VALUES (@RoleName, @Description, @Color, @Icon, @Permissions, 1, @CreatedDate)",
						new
						{
							role.RoleName,
							role.Description,
							role.Color,
							role.Icon,
							role.Permissions,
							CreatedDate = DateTime.Now
						});
				}
			}
		}

		private void CreateDefaultAdmin(SqliteConnection connection)
		{
			// Admin kullanıcısı var mı kontrol et
			var adminExists = connection.QueryFirstOrDefault(
				"SELECT Id FROM User WHERE UserName = 'admin'");

			if (adminExists == null)
			{
				// Yönetici rolünün ID'sini al
				var adminRoleId = connection.QueryFirstOrDefault<int>(
					"SELECT Id FROM Role WHERE RoleName = 'Yönetici'");

				if (adminRoleId > 0)
				{
					// Şifre hash'le (admin123)
					var password = "admin123";
					var salt = "KTSWeb2024!";
					var saltedPassword = password + salt;

					using var sha256 = System.Security.Cryptography.SHA256.Create();
					var hash = sha256.ComputeHash(System.Text.Encoding.UTF8.GetBytes(saltedPassword));
					var passwordHash = Convert.ToBase64String(hash);

					connection.Execute(@"
                INSERT INTO User (UserName, Email, PasswordHash, FirstName, LastName, RoleId, IsActive, IsEmailConfirmed, CreatedDate)
                VALUES (@UserName, @Email, @PasswordHash, @FirstName, @LastName, @RoleId, 1, 1, @CreatedDate)",
						new
						{
							UserName = "admin",
							Email = "admin@kts.com",
							PasswordHash = passwordHash,
							FirstName = "Sistem",
							LastName = "Yöneticisi",
							RoleId = adminRoleId,
							CreatedDate = DateTime.Now
						});

					//_logger?.LogInformation("Varsayılan admin kullanıcısı oluşturuldu (admin/admin123)");
				}
			}
		}



	
	}
}
