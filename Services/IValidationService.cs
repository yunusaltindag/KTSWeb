using System.ComponentModel.DataAnnotations;

namespace KTSWeb.Services
{
	public interface IValidationService
	{
		Task<ValidationResult> ValidateAsync<T>(T model) where T : class;
		Task ValidateAndThrowAsync<T>(T model) where T : class;
		Task<ValidationResult> ValidateStokAsync(Models.Entities.Stok stok, bool isUpdate = false);
		Task<ValidationResult> ValidateCariAsync(Models.Entities.Cari cari, bool isUpdate = false);
		Task<ValidationResult> ValidateKasaAsync(Models.Entities.Kasa kasa, bool isUpdate = false);
	}
}
