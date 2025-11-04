using Microsoft.Data.SqlClient;
using Serilog;

namespace KTSWeb.Data
{
    public class DatabaseHelper
    {
        private readonly string _connectionString;

        public DatabaseHelper(string connectionString)
        {
            _connectionString = connectionString;
        }

        public async Task InitializeDatabaseAsync()
        {
            try
            {
                Log.Information("Veritabanı başlatılıyor...");

                using var connection = new SqlConnection(_connectionString);
                await connection.OpenAsync();

                await CreateTablesAsync(connection);

                Log.Information("Veritabanı başarıyla başlatıldı");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Veritabanı başlatma hatası");
                throw;
            }
        }

        private async Task CreateTablesAsync(SqlConnection connection)
        {
            // Stok tablosu
            var createStokTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Stok')
                BEGIN
                    CREATE TABLE Stok (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        StokKodu NVARCHAR(50) NOT NULL UNIQUE,
                        StokAdi NVARCHAR(200) NOT NULL,
                        Barkod NVARCHAR(50),
                        Birimi NVARCHAR(20) DEFAULT 'Adet',
                        AlisFiyati DECIMAL(18,2) DEFAULT 0,
                        SatisFiyati DECIMAL(18,2) DEFAULT 0,
                        KdvOrani DECIMAL(5,2) DEFAULT 20,
                        MevcutMiktar INT DEFAULT 0,
                        MinimumStok INT DEFAULT 0,
                        MaksimumStok INT DEFAULT 0,
                        Aciklama NVARCHAR(500),
                        Aktif BIT DEFAULT 1,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        GuncellemeTarihi DATETIME2
                    );
                    CREATE INDEX IX_Stok_StokKodu ON Stok(StokKodu);
                    CREATE INDEX IX_Stok_Barkod ON Stok(Barkod);
                END";

            // Cari tablosu
            var createCariTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Cari')
                BEGIN
                    CREATE TABLE Cari (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        CariKodu NVARCHAR(50) NOT NULL UNIQUE,
                        CariAdi NVARCHAR(200) NOT NULL,
                        CariTipi NVARCHAR(20) NOT NULL DEFAULT 'Müşteri',
                        VergiNo NVARCHAR(20),
                        Telefon NVARCHAR(20),
                        Email NVARCHAR(100),
                        Adres NVARCHAR(500),
                        Bakiye DECIMAL(18,2) DEFAULT 0,
                        KrediLimiti DECIMAL(18,2) DEFAULT 0,
                        Aktif BIT DEFAULT 1,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        GuncellemeTarihi DATETIME2
                    );
                    CREATE INDEX IX_Cari_CariKodu ON Cari(CariKodu);
                    CREATE INDEX IX_Cari_CariTipi ON Cari(CariTipi);
                END";

            // StokHareketi tablosu
            var createStokHareketiTable = @"
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'StokHareketi')
                BEGIN
                    CREATE TABLE StokHareketi (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        StokId INT NOT NULL,
                        CariId INT,
                        HareketTipi NVARCHAR(20) NOT NULL,
                        Miktar INT NOT NULL,
                        BirimFiyat DECIMAL(18,2) DEFAULT 0,
                        ToplamTutar DECIMAL(18,2) DEFAULT 0,
                        HareketTarihi DATETIME2 NOT NULL DEFAULT GETDATE(),
                        Aciklama NVARCHAR(500),
                        BelgeNo NVARCHAR(50),
                        KullaniciId INT,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        FOREIGN KEY (StokId) REFERENCES Stok(Id),
                        FOREIGN KEY (CariId) REFERENCES Cari(Id)
                    );
                    CREATE INDEX IX_StokHareketi_StokId ON StokHareketi(StokId);
                    CREATE INDEX IX_StokHareketi_CariId ON StokHareketi(CariId);
                    CREATE INDEX IX_StokHareketi_HareketTarihi ON StokHareketi(HareketTarihi);
                END";

            using var command = connection.CreateCommand();

            command.CommandText = createStokTable;
            await command.ExecuteNonQueryAsync();

            command.CommandText = createCariTable;
            await command.ExecuteNonQueryAsync();

            command.CommandText = createStokHareketiTable;
            await command.ExecuteNonQueryAsync();

            Log.Information("Tablolar başarıyla oluşturuldu");
        }
    }
}
