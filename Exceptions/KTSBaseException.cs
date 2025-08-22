namespace KTSWeb.Exceptions
{
	// Base Exception
	public abstract class KTSBaseException : Exception
	{
		public string UserFriendlyMessage { get; }
		public string ErrorCode { get; }

		protected KTSBaseException(string message, string userFriendlyMessage, string errorCode)
			: base(message)
		{
			UserFriendlyMessage = userFriendlyMessage;
			ErrorCode = errorCode;
		}

		protected KTSBaseException(string message, string userFriendlyMessage, string errorCode, Exception innerException)
			: base(message, innerException)
		{
			UserFriendlyMessage = userFriendlyMessage;
			ErrorCode = errorCode;
		}
	}

	// Validation Exception
	public class ValidationException : KTSBaseException
	{
		public Dictionary<string, List<string>> ValidationErrors { get; }

		public ValidationException(string message)
			: base(message, message, "VALIDATION_ERROR")
		{
			ValidationErrors = new Dictionary<string, List<string>>();
		}

		public ValidationException(Dictionary<string, List<string>> validationErrors)
			: base("Doğrulama hatası oluştu", "Girilen bilgilerde hatalar var", "VALIDATION_ERROR")
		{
			ValidationErrors = validationErrors;
		}
	}

	// Business Logic Exception
	public class BusinessLogicException : KTSBaseException
	{
		public BusinessLogicException(string userFriendlyMessage)
			: base(userFriendlyMessage, userFriendlyMessage, "BUSINESS_LOGIC_ERROR")
		{
		}

		public BusinessLogicException(string message, string userFriendlyMessage)
			: base(message, userFriendlyMessage, "BUSINESS_LOGIC_ERROR")
		{
		}
	}

	// Database Exception
	public class DatabaseException : KTSBaseException
	{
		public DatabaseException(string message)
			: base(message, "Veritabanı hatası oluştu", "DATABASE_ERROR")
		{
		}

		public DatabaseException(string message, Exception innerException)
			: base(message, "Veritabanı hatası oluştu", "DATABASE_ERROR", innerException)
		{
		}
	}

	// File Operation Exception
	public class FileOperationException : KTSBaseException
	{
		public FileOperationException(string userFriendlyMessage)
			: base(userFriendlyMessage, userFriendlyMessage, "FILE_OPERATION_ERROR")
		{
		}

		public FileOperationException(string message, string userFriendlyMessage)
			: base(message, userFriendlyMessage, "FILE_OPERATION_ERROR")
		{
		}
	}

	// Specific Business Exceptions
	public class StokNotFoundException : BusinessLogicException
	{
		public StokNotFoundException(string stokKodu)
			: base($"'{stokKodu}' kodlu stok bulunamadı")
		{
		}
	}

	public class CariNotFoundException : BusinessLogicException
	{
		public CariNotFoundException(string cariKodu)
			: base($"'{cariKodu}' kodlu cari bulunamadı")
		{
		}
	}

	public class YetersizStokException : BusinessLogicException
	{
		public YetersizStokException(string stokAdi, int mevcutMiktar, int istenenMiktar)
			: base($"'{stokAdi}' ürünü için yetersiz stok. Mevcut: {mevcutMiktar}, İstenen: {istenenMiktar}")
		{
		}
	}

	public class DuplicateEntryException : BusinessLogicException
	{
		public DuplicateEntryException(string fieldName, string value)
			: base($"Bu {fieldName} zaten kullanılıyor: '{value}'")
		{
		}
	}


	public class KasaYetersizBakiyeException : BusinessLogicException
	{
		public KasaYetersizBakiyeException(string kasaAdi, decimal mevcutBakiye, decimal istenenTutar)
			: base($"'{kasaAdi}' kasasında yetersiz bakiye. Mevcut: {mevcutBakiye:C}, İstenen: {istenenTutar:C}")
		{
		}
	}

	public class DovizKuruNotFoundException : BusinessLogicException
	{
		public DovizKuruNotFoundException(string dovizKodu)
			: base($"'{dovizKodu}' para birimi için kur bilgisi bulunamadı")
		{
		}
	}

	public class UnauthorizedOperationException : BusinessLogicException
	{
		public UnauthorizedOperationException(string operation)
			: base($"'{operation}' işlemi için yetkiniz bulunmuyor")
		{
		}
	}
}