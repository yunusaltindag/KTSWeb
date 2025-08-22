namespace KTSWeb.Constants
{
	public static class StokFisiSabitleri
	{
		public static readonly Dictionary<string, string> FisTurleri = new()
		{
			{ "Giriş", "Stok Giriş Fişi" },
			{ "Çıkış", "Stok Çıkış Fişi" },
			{ "Transfer", "Depo Transfer Fişi" },
			{ "Sayım", "Stok Sayım Fişi" },
			{ "Üretim", "Üretim Fişi" },
			{ "Fire", "Fire Fişi" }
		};

		public static readonly Dictionary<string, string> FisDurumlari = new()
		{
			{ "Taslak", "Taslak" },
			{ "Onaylandı", "Onaylandı" },
			{ "İptal", "İptal Edildi" }
		};

		public static readonly Dictionary<string, string> HareketTurleri = new()
		{
			{ "Giriş", "Giriş" },
			{ "Çıkış", "Çıkış" },
			{ "Transfer-Giriş", "Transfer Giriş" },
			{ "Transfer-Çıkış", "Transfer Çıkış" }
		};

		public static readonly Dictionary<string, string> KaynakTurleri = new()
		{
			{ "StokFisi", "Stok Fişi" },
			{ "Satis", "Satış" },
			{ "Alis", "Alış" },
			{ "Manuel", "Manuel İşlem" }
		};
	}
}
