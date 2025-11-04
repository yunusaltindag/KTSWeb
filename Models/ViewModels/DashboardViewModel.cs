namespace KTSWeb.Models.ViewModels
{
    public class DashboardViewModel
    {
        public int ToplamStok { get; set; }
        public int ToplamCari { get; set; }
        public int KritikStok { get; set; }
        public decimal ToplamStokDegeri { get; set; }
        public decimal ToplamAlacak { get; set; }
        public decimal ToplamBorc { get; set; }
        public List<StokHareketDto>? SonHareketler { get; set; }
        public List<KritikStokDto>? KritikStoklar { get; set; }
    }

    public class StokHareketDto
    {
        public string? StokAdi { get; set; }
        public string? HareketTipi { get; set; }
        public int Miktar { get; set; }
        public DateTime HareketTarihi { get; set; }
    }

    public class KritikStokDto
    {
        public string? StokKodu { get; set; }
        public string? StokAdi { get; set; }
        public int MevcutMiktar { get; set; }
        public int MinimumStok { get; set; }
    }
}
