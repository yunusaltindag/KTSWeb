namespace KTSWeb.Models.Entities
{
	public class SatisDetay
	{
		public int Id { get; set; }
		public int SatisId { get; set; }
		public int StokId { get; set; }
		public int Miktar { get; set; }
		public decimal BirimFiyat { get; set; }
		public decimal KdvOrani { get; set; }
		public decimal Tutar { get; set; }
		public decimal KdvTutari { get; set; }
		public decimal ToplamTutar { get; set; }
	}
}
