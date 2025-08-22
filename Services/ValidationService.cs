using KTSWeb.Exceptions;
using KTSWeb.Data;
using KTSWeb.Models.Entities;
using System.ComponentModel.DataAnnotations;
using ValidationResult = System.ComponentModel.DataAnnotations.ValidationResult;
using ValidationException = KTSWeb.Exceptions.ValidationException;

namespace KTSWeb.Services
{


	public class ValidationService : IValidationService
	{
		private readonly IRepository<Stok> _stokRepository;
		private readonly IRepository<Cari> _cariRepository;
		private readonly IRepository<Kasa> _kasaRepository;
		private readonly ILogger<ValidationService> _logger;

		public ValidationService(
			IRepository<Stok> stokRepository,
			IRepository<Cari> cariRepository,
			IRepository<Kasa> kasaRepository,
			ILogger<ValidationService> logger)
		{
			_stokRepository = stokRepository;
			_cariRepository = cariRepository;
			_kasaRepository = kasaRepository;
			_logger = logger;
		}

		public async Task<CustomValidationResult> ValidateAsync<T>(T model) where T : class
		{
			var validationResults = new List<ValidationResult>();
			var validationContext = new ValidationContext(model);

			bool isValid = Validator.TryValidateObject(model, validationContext, validationResults, true);

			return new CustomValidationResult
			{
				IsValid = isValid,
				Errors = validationResults.ToDictionary(
					vr => vr.MemberNames.FirstOrDefault() ?? "General",
					vr => new List<string> { vr.ErrorMessage ?? "Doğrulama hatası" }
				)
			};
		}

		public async Task ValidateAndThrowAsync<T>(T model) where T : class
		{
			var result = await ValidateAsync(model);
			if (!result.IsValid)
			{
				throw new ValidationException(result.Errors);
			}
		}

		public async Task<CustomValidationResult> ValidateStokAsync(Stok stok, bool isUpdate = false)
		{
			var result = await ValidateAsync(stok);

			// Stok kodu benzersizlik kontrolü
			if (!string.IsNullOrEmpty(stok.StokKodu))
			{
				try
				{
					var existingStok = await _stokRepository.GetByConditionAsync(s => s.StokKodu == stok.StokKodu);
					if (existingStok != null && (!isUpdate || existingStok.Id != stok.Id))
					{
						result.AddError("StokKodu", "Bu stok kodu zaten kullanımda");
					}
				}
				catch (NotImplementedException)
				{
					// GetByConditionAsync henüz implement edilmemişse manuel kontrol yap
					var allStoks = await _stokRepository.GetAllAsync();
					var existingStok = allStoks.FirstOrDefault(s => s.StokKodu == stok.StokKodu);
					if (existingStok != null && (!isUpdate || existingStok.Id != stok.Id))
					{
						result.AddError("StokKodu", "Bu stok kodu zaten kullanımda");
					}
				}
			}

			// Barkod benzersizlik kontrolü
			if (!string.IsNullOrEmpty(stok.Barkod))
			{
				try
				{
					var existingStok = await _stokRepository.GetByConditionAsync(s => s.Barkod == stok.Barkod);
					if (existingStok != null && (!isUpdate || existingStok.Id != stok.Id))
					{
						result.AddError("Barkod", "Bu barkod zaten kullanımda");
					}
				}
				catch (NotImplementedException)
				{
					var allStoks = await _stokRepository.GetAllAsync();
					var existingStok = allStoks.FirstOrDefault(s => s.Barkod == stok.Barkod);
					if (existingStok != null && (!isUpdate || existingStok.Id != stok.Id))
					{
						result.AddError("Barkod", "Bu barkod zaten kullanımda");
					}
				}
			}

			// Fiyat kontrolleri
			if (stok.AlisFiyati < 0)
			{
				result.AddError("AlisFiyati", "Alış fiyatı negatif olamaz");
			}

			if (stok.SatisFiyati < 0)
			{
				result.AddError("SatisFiyati", "Satış fiyatı negatif olamaz");
			}

			if (stok.SatisFiyati < stok.AlisFiyati && stok.SatisFiyati > 0)
			{
				result.AddError("SatisFiyati", "Satış fiyatı alış fiyatından düşük olamaz");
			}

			// Stok miktarı kontrolleri
			if (stok.MevcutMiktar < 0)
			{
				result.AddError("MevcutMiktar", "Mevcut miktar negatif olamaz");
			}

			if (stok.MinimumStok < 0)
			{
				result.AddError("MinimumStok", "Minimum stok negatif olamaz");
			}

			if (stok.MaksimumStok < stok.MinimumStok && stok.MaksimumStok > 0)
			{
				result.AddError("MaksimumStok", "Maksimum stok minimum stoktan küçük olamaz");
			}

			return result;
		}

		public async Task<CustomValidationResult> ValidateCariAsync(Cari cari, bool isUpdate = false)
		{
			var result = await ValidateAsync(cari);

			// Cari kodu benzersizlik kontrolü
			if (!string.IsNullOrEmpty(cari.CariKodu))
			{
				try
				{
					var existingCari = await _cariRepository.GetByConditionAsync(c => c.CariKodu == cari.CariKodu);
					if (existingCari != null && (!isUpdate || existingCari.Id != cari.Id))
					{
						result.AddError("CariKodu", "Bu cari kodu zaten kullanımda");
					}
				}
				catch (NotImplementedException)
				{
					var allCariler = await _cariRepository.GetAllAsync();
					var existingCari = allCariler.FirstOrDefault(c => c.CariKodu == cari.CariKodu);
					if (existingCari != null && (!isUpdate || existingCari.Id != cari.Id))
					{
						result.AddError("CariKodu", "Bu cari kodu zaten kullanımda");
					}
				}
			}

			// Email format kontrolü
			if (!string.IsNullOrEmpty(cari.Email) && !IsValidEmail(cari.Email))
			{
				result.AddError("Email", "Geçerli bir email adresi girin");
			}

			// Telefon format kontrolü
			if (!string.IsNullOrEmpty(cari.Telefon) && !IsValidPhone(cari.Telefon))
			{
				result.AddError("Telefon", "Geçerli bir telefon numarası girin");
			}

			// Vergi numarası kontrolü
			if (!string.IsNullOrEmpty(cari.VergiNo) && !IsValidTaxNumber(cari.VergiNo))
			{
				result.AddError("VergiNo", "Geçerli bir vergi numarası girin");
			}

			return result;
		}

		public async Task<CustomValidationResult> ValidateKasaAsync(Kasa kasa, bool isUpdate = false)
		{
			var result = await ValidateAsync(kasa);

			// Açıklama kontrolü (Kasa entity'sinde genelde Aciklama field'ı var)
			if (!string.IsNullOrEmpty(kasa.Aciklama) && kasa.Aciklama.Length > 500)
			{
				result.AddError("Aciklama", "Açıklama en fazla 500 karakter olabilir");
			}

			// Tutar kontrolü
			if (kasa.Tutar < 0)
			{
				result.AddError("Tutar", "Tutar negatif olamaz");
			}

			return result;
		}

		private bool IsValidEmail(string email)
		{
			try
			{
				var addr = new System.Net.Mail.MailAddress(email);
				return addr.Address == email;
			}
			catch
			{
				return false;
			}
		}

		private bool IsValidPhone(string phone)
		{
			// Türkiye telefon numarası formatları için basit kontrol
			var cleanPhone = phone.Replace(" ", "").Replace("-", "").Replace("(", "").Replace(")", "");
			return cleanPhone.Length >= 10 && cleanPhone.All(char.IsDigit);
		}

		private bool IsValidTaxNumber(string taxNumber)
		{
			// Türkiye vergi numarası 10 haneli olmalı
			var cleanTaxNumber = taxNumber.Replace(" ", "").Replace("-", "");
			return cleanTaxNumber.Length == 10 && cleanTaxNumber.All(char.IsDigit);
		}

		Task<ValidationResult> IValidationService.ValidateAsync<T>(T model)
		{
			throw new NotImplementedException();
		}

		Task<ValidationResult> IValidationService.ValidateStokAsync(Stok stok, bool isUpdate)
		{
			throw new NotImplementedException();
		}

		Task<ValidationResult> IValidationService.ValidateCariAsync(Cari cari, bool isUpdate)
		{
			throw new NotImplementedException();
		}

		Task<ValidationResult> IValidationService.ValidateKasaAsync(Kasa kasa, bool isUpdate)
		{
			throw new NotImplementedException();
		}
	}

	// Custom ValidationResult sınıfı - namespace çakışmasını önlemek için
	public class CustomValidationResult
	{
		public bool IsValid { get; set; } = true;
		public Dictionary<string, List<string>> Errors { get; set; } = new Dictionary<string, List<string>>();

		public void AddError(string field, string message)
		{
			if (!Errors.ContainsKey(field))
			{
				Errors[field] = new List<string>();
			}
			Errors[field].Add(message);
			IsValid = false;
		}
	}
}