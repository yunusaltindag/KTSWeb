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

                // Tabloları sırasıyla oluştur
                await CreateBaseTablesAsync(connection);
                await CreateStokTablesAsync(connection);
                await CreateCariTablesAsync(connection);
                await CreateDepoSubeTablesAsync(connection);
                await CreateFisTablesAsync(connection);
                await CreateBankaTablesAsync(connection);
                await CreateFaturaTablesAsync(connection);
                await CreateSystemTablesAsync(connection);
                await InsertDefaultDataAsync(connection);

                Log.Information("Veritabanı başarıyla başlatıldı");
            }
            catch (Exception ex)
            {
                Log.Error(ex, "Veritabanı başlatma hatası");
                throw;
            }
        }

        private async Task CreateBaseTablesAsync(SqlConnection connection)
        {
            var sql = @"
                -- Role Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Role')
                BEGIN
                    CREATE TABLE Role (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        RolAdi NVARCHAR(50) NOT NULL UNIQUE,
                        Aciklama NVARCHAR(200),
                        Renk NVARCHAR(20) DEFAULT '#3B82F6',
                        Ikon NVARCHAR(50) DEFAULT 'bi-person',
                        Aktif BIT DEFAULT 1,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        Yetkiler NVARCHAR(MAX) DEFAULT '{}'
                    );
                END

                -- Sube Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Sube')
                BEGIN
                    CREATE TABLE Sube (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        SubeKodu NVARCHAR(50) NOT NULL UNIQUE,
                        SubeAdi NVARCHAR(100) NOT NULL,
                        Adres NVARCHAR(500),
                        Yetkili NVARCHAR(100),
                        Telefon NVARCHAR(20),
                        Email NVARCHAR(100),
                        VergiNo NVARCHAR(20),
                        VergiDairesi NVARCHAR(100),
                        MerkezSubeMi BIT DEFAULT 0,
                        Aktif BIT DEFAULT 1,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE()
                    );
                    CREATE INDEX IX_Sube_SubeKodu ON Sube(SubeKodu);
                END

                -- User Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'User')
                BEGIN
                    CREATE TABLE [User] (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        KullaniciAdi NVARCHAR(50) NOT NULL UNIQUE,
                        Email NVARCHAR(100) NOT NULL UNIQUE,
                        PasswordHash NVARCHAR(500) NOT NULL,
                        Ad NVARCHAR(100) NOT NULL,
                        Soyad NVARCHAR(100) NOT NULL,
                        Telefon NVARCHAR(20),
                        RoleId INT NOT NULL,
                        SubeId INT,
                        ProfilResmi NVARCHAR(200),
                        Aktif BIT DEFAULT 1,
                        SonGirisTarihi DATETIME2,
                        SonGirisIP NVARCHAR(50),
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        GuncellemeTarihi DATETIME2,
                        FOREIGN KEY (RoleId) REFERENCES Role(Id),
                        FOREIGN KEY (SubeId) REFERENCES Sube(Id)
                    );
                    CREATE INDEX IX_User_KullaniciAdi ON [User](KullaniciAdi);
                    CREATE INDEX IX_User_Email ON [User](Email);
                    CREATE INDEX IX_User_RoleId ON [User](RoleId);
                END

                -- ParaBirimi Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'ParaBirimi')
                BEGIN
                    CREATE TABLE ParaBirimi (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        Kod NVARCHAR(10) NOT NULL UNIQUE,
                        Ad NVARCHAR(50) NOT NULL,
                        Sembol NVARCHAR(10),
                        Aktif BIT DEFAULT 1,
                        VarsayilanMi BIT DEFAULT 0,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE()
                    );
                END

                -- DovizKuru Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DovizKuru')
                BEGIN
                    CREATE TABLE DovizKuru (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        DovizKodu NVARCHAR(10) NOT NULL,
                        DovizAdi NVARCHAR(50) NOT NULL,
                        AlisFiyati DECIMAL(18,6) NOT NULL,
                        SatisFiyati DECIMAL(18,6) NOT NULL,
                        Tarih DATETIME2 NOT NULL,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        Kaynak NVARCHAR(50) DEFAULT 'TCMB'
                    );
                    CREATE INDEX IX_DovizKuru_DovizKodu ON DovizKuru(DovizKodu);
                    CREATE INDEX IX_DovizKuru_Tarih ON DovizKuru(Tarih);
                END";

            using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
            Log.Information("Temel tablolar oluşturuldu");
        }

        private async Task CreateStokTablesAsync(SqlConnection connection)
        {
            var sql = @"
                -- StokKategori Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'StokKategori')
                BEGIN
                    CREATE TABLE StokKategori (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        KategoriAdi NVARCHAR(100) NOT NULL,
                        KategoriKodu NVARCHAR(50),
                        Aciklama NVARCHAR(500),
                        UstKategoriId INT,
                        Renk NVARCHAR(20) DEFAULT '#3B82F6',
                        Ikon NVARCHAR(50) DEFAULT 'bi-box',
                        Aktif BIT DEFAULT 1,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        FOREIGN KEY (UstKategoriId) REFERENCES StokKategori(Id)
                    );
                    CREATE INDEX IX_StokKategori_UstKategoriId ON StokKategori(UstKategoriId);
                END

                -- StokMarka Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'StokMarka')
                BEGIN
                    CREATE TABLE StokMarka (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        MarkaAdi NVARCHAR(100) NOT NULL UNIQUE,
                        Aciklama NVARCHAR(500),
                        LogoUrl NVARCHAR(200),
                        Aktif BIT DEFAULT 1,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE()
                    );
                END

                -- Stok Tablosu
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
                        KategoriId INT,
                        MarkaId INT,
                        RafKodu NVARCHAR(50),
                        Aktif BIT DEFAULT 1,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        GuncellemeTarihi DATETIME2,
                        FOREIGN KEY (KategoriId) REFERENCES StokKategori(Id),
                        FOREIGN KEY (MarkaId) REFERENCES StokMarka(Id)
                    );
                    CREATE INDEX IX_Stok_StokKodu ON Stok(StokKodu);
                    CREATE INDEX IX_Stok_Barkod ON Stok(Barkod);
                    CREATE INDEX IX_Stok_KategoriId ON Stok(KategoriId);
                    CREATE INDEX IX_Stok_MarkaId ON Stok(MarkaId);
                END

                -- StokHareketi Tablosu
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
                        FOREIGN KEY (StokId) REFERENCES Stok(Id)
                    );
                    CREATE INDEX IX_StokHareketi_StokId ON StokHareketi(StokId);
                    CREATE INDEX IX_StokHareketi_CariId ON StokHareketi(CariId);
                    CREATE INDEX IX_StokHareketi_HareketTarihi ON StokHareketi(HareketTarihi);
                END";

            using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
            Log.Information("Stok tabloları oluşturuldu");
        }

        private async Task CreateCariTablesAsync(SqlConnection connection)
        {
            var sql = @"
                -- Cari Tablosu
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

            using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
            Log.Information("Cari tabloları oluşturuldu");
        }

        private async Task CreateDepoSubeTablesAsync(SqlConnection connection)
        {
            var sql = @"
                -- Depo Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Depo')
                BEGIN
                    CREATE TABLE Depo (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        DepoKodu NVARCHAR(50) NOT NULL UNIQUE,
                        DepoAdi NVARCHAR(100) NOT NULL,
                        SubeId INT,
                        Adres NVARCHAR(500),
                        Sorumlu NVARCHAR(100),
                        Telefon NVARCHAR(20),
                        Aciklama NVARCHAR(500),
                        AnaDepoMu BIT DEFAULT 0,
                        Aktif BIT DEFAULT 1,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        FOREIGN KEY (SubeId) REFERENCES Sube(Id)
                    );
                    CREATE INDEX IX_Depo_DepoKodu ON Depo(DepoKodu);
                    CREATE INDEX IX_Depo_SubeId ON Depo(SubeId);
                END";

            using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
            Log.Information("Depo/Şube tabloları oluşturuldu");
        }

        private async Task CreateFisTablesAsync(SqlConnection connection)
        {
            var sql = @"
                -- StokFisi Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'StokFisi')
                BEGIN
                    CREATE TABLE StokFisi (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        FisNo NVARCHAR(50) NOT NULL UNIQUE,
                        FisTuru NVARCHAR(20) NOT NULL,
                        FisTarihi DATETIME2 NOT NULL DEFAULT GETDATE(),
                        DepoId INT NOT NULL,
                        SubeId INT,
                        CariId INT,
                        ParaBirimi NVARCHAR(10) DEFAULT 'TRY',
                        DovizKuru DECIMAL(18,6),
                        ToplamTutar DECIMAL(18,2) DEFAULT 0,
                        ToplamKdv DECIMAL(18,2) DEFAULT 0,
                        GenelToplam DECIMAL(18,2) DEFAULT 0,
                        Aciklama NVARCHAR(500),
                        BelgeNo NVARCHAR(50),
                        ReferansNo NVARCHAR(50),
                        Durum NVARCHAR(20) DEFAULT 'Taslak',
                        OnayTarihi DATETIME2,
                        OnaylayanKullaniciId INT,
                        OlusturanKullaniciId INT NOT NULL,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        GuncellemeTarihi DATETIME2,
                        FOREIGN KEY (DepoId) REFERENCES Depo(Id),
                        FOREIGN KEY (SubeId) REFERENCES Sube(Id),
                        FOREIGN KEY (CariId) REFERENCES Cari(Id)
                    );
                    CREATE INDEX IX_StokFisi_FisNo ON StokFisi(FisNo);
                    CREATE INDEX IX_StokFisi_FisTuru ON StokFisi(FisTuru);
                    CREATE INDEX IX_StokFisi_FisTarihi ON StokFisi(FisTarihi);
                END

                -- StokFisiDetay Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'StokFisiDetay')
                BEGIN
                    CREATE TABLE StokFisiDetay (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        StokFisiId INT NOT NULL,
                        StokId INT NOT NULL,
                        Miktar INT NOT NULL,
                        BirimFiyat DECIMAL(18,2) DEFAULT 0,
                        KdvOrani DECIMAL(5,2) DEFAULT 0,
                        Tutar DECIMAL(18,2) DEFAULT 0,
                        KdvTutari DECIMAL(18,2) DEFAULT 0,
                        ToplamTutar DECIMAL(18,2) DEFAULT 0,
                        Aciklama NVARCHAR(500),
                        SayilanMiktar INT,
                        FarkMiktar INT,
                        SiraNo INT DEFAULT 1,
                        FOREIGN KEY (StokFisiId) REFERENCES StokFisi(Id) ON DELETE CASCADE,
                        FOREIGN KEY (StokId) REFERENCES Stok(Id)
                    );
                    CREATE INDEX IX_StokFisiDetay_StokFisiId ON StokFisiDetay(StokFisiId);
                    CREATE INDEX IX_StokFisiDetay_StokId ON StokFisiDetay(StokId);
                END

                -- DepoTransferFisi Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DepoTransferFisi')
                BEGIN
                    CREATE TABLE DepoTransferFisi (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        FisNo NVARCHAR(50) NOT NULL UNIQUE,
                        FisTarihi DATETIME2 NOT NULL DEFAULT GETDATE(),
                        KaynakDepoId INT NOT NULL,
                        HedefDepoId INT NOT NULL,
                        KaynakSubeId INT,
                        HedefSubeId INT,
                        Aciklama NVARCHAR(500),
                        BelgeNo NVARCHAR(50),
                        Durum NVARCHAR(20) DEFAULT 'Taslak',
                        SevkTarihi DATETIME2,
                        TeslimTarihi DATETIME2,
                        TeslimAlan NVARCHAR(100),
                        TeslimEden NVARCHAR(100),
                        OlusturanKullaniciId INT NOT NULL,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        GuncellemeTarihi DATETIME2,
                        FOREIGN KEY (KaynakDepoId) REFERENCES Depo(Id),
                        FOREIGN KEY (HedefDepoId) REFERENCES Depo(Id),
                        FOREIGN KEY (KaynakSubeId) REFERENCES Sube(Id),
                        FOREIGN KEY (HedefSubeId) REFERENCES Sube(Id)
                    );
                    CREATE INDEX IX_DepoTransferFisi_FisNo ON DepoTransferFisi(FisNo);
                    CREATE INDEX IX_DepoTransferFisi_KaynakDepoId ON DepoTransferFisi(KaynakDepoId);
                    CREATE INDEX IX_DepoTransferFisi_HedefDepoId ON DepoTransferFisi(HedefDepoId);
                END

                -- DepoTransferDetay Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'DepoTransferDetay')
                BEGIN
                    CREATE TABLE DepoTransferDetay (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        DepoTransferFisiId INT NOT NULL,
                        StokId INT NOT NULL,
                        Miktar INT NOT NULL,
                        TeslimAlinanMiktar INT,
                        Aciklama NVARCHAR(500),
                        SiraNo INT DEFAULT 1,
                        FOREIGN KEY (DepoTransferFisiId) REFERENCES DepoTransferFisi(Id) ON DELETE CASCADE,
                        FOREIGN KEY (StokId) REFERENCES Stok(Id)
                    );
                    CREATE INDEX IX_DepoTransferDetay_DepoTransferFisiId ON DepoTransferDetay(DepoTransferFisiId);
                    CREATE INDEX IX_DepoTransferDetay_StokId ON DepoTransferDetay(StokId);
                END

                -- CekSenet Tablosu (CariFisi için önce oluşturulmalı)
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CekSenet')
                BEGIN
                    CREATE TABLE CekSenet (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        CekNo NVARCHAR(50) NOT NULL UNIQUE,
                        Turu NVARCHAR(20) NOT NULL DEFAULT 'Çek',
                        Tipi NVARCHAR(20) NOT NULL DEFAULT 'Müşteri',
                        CariId INT,
                        BankaSube NVARCHAR(100),
                        HesapNo NVARCHAR(50),
                        Tutar DECIMAL(18,2) NOT NULL,
                        ParaBirimi NVARCHAR(10) DEFAULT 'TRY',
                        VadeTarihi DATETIME2 NOT NULL,
                        Durum NVARCHAR(20) DEFAULT 'Portföyde',
                        TahsilTarihi DATETIME2,
                        OdemeTarihi DATETIME2,
                        Aciklama NVARCHAR(500),
                        OlusturanKullaniciId INT NOT NULL,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        GuncellemeTarihi DATETIME2,
                        FOREIGN KEY (CariId) REFERENCES Cari(Id)
                    );
                    CREATE INDEX IX_CekSenet_CekNo ON CekSenet(CekNo);
                    CREATE INDEX IX_CekSenet_VadeTarihi ON CekSenet(VadeTarihi);
                END";

            using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
            Log.Information("Fiş tabloları oluşturuldu");
        }

        private async Task CreateBankaTablesAsync(SqlConnection connection)
        {
            var sql = @"
                -- Banka Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Banka')
                BEGIN
                    CREATE TABLE Banka (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        BankaAdi NVARCHAR(100) NOT NULL,
                        BankaKodu NVARCHAR(50),
                        SwiftKodu NVARCHAR(50),
                        Telefon NVARCHAR(20),
                        Adres NVARCHAR(500),
                        Aktif BIT DEFAULT 1,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE()
                    );
                END

                -- BankaHesap Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'BankaHesap')
                BEGIN
                    CREATE TABLE BankaHesap (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        BankaId INT NOT NULL,
                        SubeId INT,
                        HesapAdi NVARCHAR(100) NOT NULL,
                        HesapNo NVARCHAR(50) NOT NULL UNIQUE,
                        IBAN NVARCHAR(50),
                        ParaBirimi NVARCHAR(10) DEFAULT 'TRY',
                        Bakiye DECIMAL(18,2) DEFAULT 0,
                        Yetkili NVARCHAR(100),
                        Aciklama NVARCHAR(500),
                        Aktif BIT DEFAULT 1,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        FOREIGN KEY (BankaId) REFERENCES Banka(Id),
                        FOREIGN KEY (SubeId) REFERENCES Sube(Id)
                    );
                    CREATE INDEX IX_BankaHesap_BankaId ON BankaHesap(BankaId);
                    CREATE INDEX IX_BankaHesap_HesapNo ON BankaHesap(HesapNo);
                END

                -- CariFisi Tablosu (BankaHesap'a bağlı)
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'CariFisi')
                BEGIN
                    CREATE TABLE CariFisi (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        FisNo NVARCHAR(50) NOT NULL UNIQUE,
                        FisTuru NVARCHAR(20) NOT NULL,
                        FisTarihi DATETIME2 NOT NULL DEFAULT GETDATE(),
                        CariId INT NOT NULL,
                        SubeId INT,
                        OdemeTipi NVARCHAR(20) DEFAULT 'Nakit',
                        ParaBirimi NVARCHAR(10) DEFAULT 'TRY',
                        DovizKuru DECIMAL(18,6),
                        Tutar DECIMAL(18,2) NOT NULL,
                        TutarTL DECIMAL(18,2) NOT NULL,
                        Aciklama NVARCHAR(500),
                        BelgeNo NVARCHAR(50),
                        KartSonDort NVARCHAR(50),
                        KartBankasi NVARCHAR(100),
                        TaksitSayisi INT,
                        CekId INT,
                        BankaHesapId INT,
                        Durum NVARCHAR(20) DEFAULT 'Onaylandı',
                        OlusturanKullaniciId INT NOT NULL,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        GuncellemeTarihi DATETIME2,
                        FOREIGN KEY (CariId) REFERENCES Cari(Id),
                        FOREIGN KEY (SubeId) REFERENCES Sube(Id),
                        FOREIGN KEY (CekId) REFERENCES CekSenet(Id),
                        FOREIGN KEY (BankaHesapId) REFERENCES BankaHesap(Id)
                    );
                    CREATE INDEX IX_CariFisi_FisNo ON CariFisi(FisNo);
                    CREATE INDEX IX_CariFisi_CariId ON CariFisi(CariId);
                    CREATE INDEX IX_CariFisi_FisTarihi ON CariFisi(FisTarihi);
                END

                -- BankaHareketi Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'BankaHareketi')
                BEGIN
                    CREATE TABLE BankaHareketi (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        BankaHesapId INT NOT NULL,
                        HareketTipi NVARCHAR(20) NOT NULL,
                        HareketTarihi DATETIME2 NOT NULL DEFAULT GETDATE(),
                        Tutar DECIMAL(18,2) NOT NULL,
                        Aciklama NVARCHAR(500),
                        BelgeNo NVARCHAR(50),
                        ReferansNo NVARCHAR(50),
                        CariId INT,
                        CariFisiId INT,
                        OlusturanKullaniciId INT NOT NULL,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        FOREIGN KEY (BankaHesapId) REFERENCES BankaHesap(Id),
                        FOREIGN KEY (CariId) REFERENCES Cari(Id),
                        FOREIGN KEY (CariFisiId) REFERENCES CariFisi(Id)
                    );
                    CREATE INDEX IX_BankaHareketi_BankaHesapId ON BankaHareketi(BankaHesapId);
                    CREATE INDEX IX_BankaHareketi_HareketTarihi ON BankaHareketi(HareketTarihi);
                END";

            using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
            Log.Information("Banka tabloları oluşturuldu");
        }

        private async Task CreateFaturaTablesAsync(SqlConnection connection)
        {
            var sql = @"
                -- Fatura Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Fatura')
                BEGIN
                    CREATE TABLE Fatura (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        FaturaNo NVARCHAR(50) NOT NULL UNIQUE,
                        FaturaTuru NVARCHAR(20) NOT NULL DEFAULT 'Satış',
                        FaturaTarihi DATETIME2 NOT NULL DEFAULT GETDATE(),
                        CariId INT NOT NULL,
                        SubeId INT,
                        StokFisiId INT,
                        ParaBirimi NVARCHAR(10) DEFAULT 'TRY',
                        DovizKuru DECIMAL(18,6),
                        AraToplam DECIMAL(18,2) DEFAULT 0,
                        ToplamKdv DECIMAL(18,2) DEFAULT 0,
                        GenelToplam DECIMAL(18,2) DEFAULT 0,
                        Aciklama NVARCHAR(500),
                        VadeTarihi DATETIME2,
                        Durum NVARCHAR(20) DEFAULT 'Açık',
                        OdenenTutar DECIMAL(18,2) DEFAULT 0,
                        KalanTutar DECIMAL(18,2) DEFAULT 0,
                        OlusturanKullaniciId INT NOT NULL,
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        GuncellemeTarihi DATETIME2,
                        FOREIGN KEY (CariId) REFERENCES Cari(Id),
                        FOREIGN KEY (SubeId) REFERENCES Sube(Id),
                        FOREIGN KEY (StokFisiId) REFERENCES StokFisi(Id)
                    );
                    CREATE INDEX IX_Fatura_FaturaNo ON Fatura(FaturaNo);
                    CREATE INDEX IX_Fatura_CariId ON Fatura(CariId);
                    CREATE INDEX IX_Fatura_FaturaTarihi ON Fatura(FaturaTarihi);
                END

                -- FaturaDetay Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'FaturaDetay')
                BEGIN
                    CREATE TABLE FaturaDetay (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        FaturaId INT NOT NULL,
                        StokId INT,
                        Aciklama NVARCHAR(200),
                        Miktar INT NOT NULL,
                        BirimFiyat DECIMAL(18,2) NOT NULL,
                        KdvOrani DECIMAL(5,2) NOT NULL,
                        Tutar DECIMAL(18,2) NOT NULL,
                        KdvTutari DECIMAL(18,2) NOT NULL,
                        ToplamTutar DECIMAL(18,2) NOT NULL,
                        SiraNo INT DEFAULT 1,
                        FOREIGN KEY (FaturaId) REFERENCES Fatura(Id) ON DELETE CASCADE,
                        FOREIGN KEY (StokId) REFERENCES Stok(Id)
                    );
                    CREATE INDEX IX_FaturaDetay_FaturaId ON FaturaDetay(FaturaId);
                    CREATE INDEX IX_FaturaDetay_StokId ON FaturaDetay(StokId);
                END";

            using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
            Log.Information("Fatura tabloları oluşturuldu");
        }

        private async Task CreateSystemTablesAsync(SqlConnection connection)
        {
            var sql = @"
                -- FisNumarator Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'FisNumarator')
                BEGIN
                    CREATE TABLE FisNumarator (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        FisTuru NVARCHAR(50) NOT NULL UNIQUE,
                        Prefix NVARCHAR(20) NOT NULL,
                        SonNumara INT DEFAULT 0,
                        BaslangicNumarasi INT DEFAULT 1,
                        NumaraUzunlugu INT DEFAULT 6,
                        YilEkle BIT DEFAULT 1,
                        AyEkle BIT DEFAULT 0,
                        Format NVARCHAR(100),
                        GuncellemeTarihi DATETIME2 DEFAULT GETDATE()
                    );
                END

                -- AuditLog Tablosu
                IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'AuditLog')
                BEGIN
                    CREATE TABLE AuditLog (
                        Id INT IDENTITY(1,1) PRIMARY KEY,
                        KullaniciId INT NOT NULL,
                        Islem NVARCHAR(50) NOT NULL,
                        TabloAdi NVARCHAR(100) NOT NULL,
                        KayitId INT,
                        EskiDeger NVARCHAR(MAX),
                        YeniDeger NVARCHAR(MAX),
                        IPAdresi NVARCHAR(50),
                        UserAgent NVARCHAR(500),
                        OlusturmaTarihi DATETIME2 DEFAULT GETDATE(),
                        FOREIGN KEY (KullaniciId) REFERENCES [User](Id)
                    );
                    CREATE INDEX IX_AuditLog_KullaniciId ON AuditLog(KullaniciId);
                    CREATE INDEX IX_AuditLog_TabloAdi ON AuditLog(TabloAdi);
                    CREATE INDEX IX_AuditLog_OlusturmaTarihi ON AuditLog(OlusturmaTarihi);
                END";

            using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
            Log.Information("Sistem tabloları oluşturuldu");
        }

        private async Task InsertDefaultDataAsync(SqlConnection connection)
        {
            var sql = @"
                -- Varsayılan Para Birimleri
                IF NOT EXISTS (SELECT * FROM ParaBirimi WHERE Kod = 'TRY')
                BEGIN
                    INSERT INTO ParaBirimi (Kod, Ad, Sembol, VarsayilanMi, Aktif) VALUES ('TRY', 'Türk Lirası', '₺', 1, 1);
                    INSERT INTO ParaBirimi (Kod, Ad, Sembol, VarsayilanMi, Aktif) VALUES ('USD', 'Amerikan Doları', '$', 0, 1);
                    INSERT INTO ParaBirimi (Kod, Ad, Sembol, VarsayilanMi, Aktif) VALUES ('EUR', 'Euro', '€', 0, 1);
                    INSERT INTO ParaBirimi (Kod, Ad, Sembol, VarsayilanMi, Aktif) VALUES ('GBP', 'İngiliz Sterlini', '£', 0, 1);
                END

                -- Varsayılan Rol
                IF NOT EXISTS (SELECT * FROM Role WHERE RolAdi = 'Yönetici')
                BEGIN
                    INSERT INTO Role (RolAdi, Aciklama, Renk, Ikon, Yetkiler)
                    VALUES ('Yönetici', 'Sistem yöneticisi - Tüm yetkiler', '#DC2626', 'bi-shield', '{}');
                END

                -- Varsayılan Şube
                IF NOT EXISTS (SELECT * FROM Sube WHERE SubeKodu = 'MERKEZ')
                BEGIN
                    INSERT INTO Sube (SubeKodu, SubeAdi, MerkezSubeMi, Aktif)
                    VALUES ('MERKEZ', 'Merkez Şube', 1, 1);
                END

                -- Varsayılan Admin Kullanıcı (Şifre: admin123)
                IF NOT EXISTS (SELECT * FROM [User] WHERE KullaniciAdi = 'admin')
                BEGIN
                    DECLARE @RoleId INT = (SELECT Id FROM Role WHERE RolAdi = 'Yönetici');
                    DECLARE @SubeId INT = (SELECT Id FROM Sube WHERE SubeKodu = 'MERKEZ');

                    INSERT INTO [User] (KullaniciAdi, Email, PasswordHash, Ad, Soyad, RoleId, SubeId, Aktif)
                    VALUES ('admin', 'admin@ktsweb.com',
                            'jGl25bVBBBW96Qi9Te4V37Fnqchz/Eu4qB9vKrRIqRg=', -- admin123
                            'Sistem', 'Yöneticisi', @RoleId, @SubeId, 1);
                END

                -- Varsayılan Ana Depo
                IF NOT EXISTS (SELECT * FROM Depo WHERE DepoKodu = 'ANA')
                BEGIN
                    DECLARE @SubeId INT = (SELECT Id FROM Sube WHERE SubeKodu = 'MERKEZ');
                    INSERT INTO Depo (DepoKodu, DepoAdi, SubeId, AnaDepoMu, Aktif)
                    VALUES ('ANA', 'Ana Depo', @SubeId, 1, 1);
                END

                -- Varsayılan Fiş Numaratörleri
                IF NOT EXISTS (SELECT * FROM FisNumarator WHERE FisTuru = 'StokGiris')
                BEGIN
                    INSERT INTO FisNumarator (FisTuru, Prefix, SonNumara, Format) VALUES ('StokGiris', 'GRS', 0, '{PREFIX}-{YEAR}-{NUMBER}');
                    INSERT INTO FisNumarator (FisTuru, Prefix, SonNumara, Format) VALUES ('StokCikis', 'CKS', 0, '{PREFIX}-{YEAR}-{NUMBER}');
                    INSERT INTO FisNumarator (FisTuru, Prefix, SonNumara, Format) VALUES ('StokSayim', 'SYM', 0, '{PREFIX}-{YEAR}-{NUMBER}');
                    INSERT INTO FisNumarator (FisTuru, Prefix, SonNumara, Format) VALUES ('StokFire', 'FRE', 0, '{PREFIX}-{YEAR}-{NUMBER}');
                    INSERT INTO FisNumarator (FisTuru, Prefix, SonNumara, Format) VALUES ('DepoTransfer', 'TRN', 0, '{PREFIX}-{YEAR}-{NUMBER}');
                    INSERT INTO FisNumarator (FisTuru, Prefix, SonNumara, Format) VALUES ('CariTahsilat', 'THS', 0, '{PREFIX}-{YEAR}-{NUMBER}');
                    INSERT INTO FisNumarator (FisTuru, Prefix, SonNumara, Format) VALUES ('CariOdeme', 'ODM', 0, '{PREFIX}-{YEAR}-{NUMBER}');
                    INSERT INTO FisNumarator (FisTuru, Prefix, SonNumara, Format) VALUES ('SatisFatura', 'SF', 0, '{PREFIX}-{YEAR}-{NUMBER}');
                    INSERT INTO FisNumarator (FisTuru, Prefix, SonNumara, Format) VALUES ('AlisFatura', 'AF', 0, '{PREFIX}-{YEAR}-{NUMBER}');
                END";

            using var command = connection.CreateCommand();
            command.CommandText = sql;
            await command.ExecuteNonQueryAsync();
            Log.Information("Varsayılan veriler eklendi");
        }
    }
}
