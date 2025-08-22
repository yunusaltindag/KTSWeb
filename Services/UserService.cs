using Dapper;
using KTSWeb.Data;
using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;
using Microsoft.Data.Sqlite;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace KTSWeb.Services
{
	public class UserService : IUserService
	{
		private readonly IRepository<User> _userRepository;
		private readonly IRepository<Role> _roleRepository;
		private readonly string _connectionString;
		private readonly IWebHostEnvironment _webHostEnvironment;
		private readonly ILogger<UserService> _logger;

		public UserService(
			IRepository<User> userRepository,
			IRepository<Role> roleRepository,
			string connectionString,
			IWebHostEnvironment webHostEnvironment,
			ILogger<UserService> logger)
		{
			_userRepository = userRepository;
			_roleRepository = roleRepository;
			_connectionString = connectionString;
			_webHostEnvironment = webHostEnvironment;
			_logger = logger;
		}

		public async Task<User> AuthenticateAsync(string userNameOrEmail, string password)
		{
			try
			{
				using var connection = new SqliteConnection(_connectionString);

				var user = await connection.QueryFirstOrDefaultAsync<User>(@"
                    SELECT u.*, r.RoleName, r.Permissions 
                    FROM User u
                    INNER JOIN Role r ON u.RoleId = r.Id
                    WHERE (u.UserName = @userNameOrEmail OR u.Email = @userNameOrEmail) 
                      AND u.IsActive = 1 AND r.IsActive = 1",
					new { userNameOrEmail });

				if (user != null && VerifyPassword(password, user.PasswordHash))
				{
					return user;
				}

				return null;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kullanıcı doğrulama hatası");
				return null;
			}
		}

		public async Task<User> GetUserByIdAsync(int id)
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryFirstOrDefaultAsync<User>(@"
                SELECT u.*, r.RoleName, r.Permissions 
                FROM User u
                INNER JOIN Role r ON u.RoleId = r.Id
                WHERE u.Id = @id", new { id });
		}

		public async Task<User> GetUserByUserNameAsync(string userName)
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryFirstOrDefaultAsync<User>(@"
                SELECT * FROM User WHERE UserName = @userName", new { userName });
		}

		public async Task<User> GetUserByEmailAsync(string email)
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryFirstOrDefaultAsync<User>(@"
                SELECT * FROM User WHERE Email = @email", new { email });
		}

		public async Task<IEnumerable<User>> GetAllUsersAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryAsync<User>(@"
                SELECT u.*, r.RoleName 
                FROM User u
                INNER JOIN Role r ON u.RoleId = r.Id
                ORDER BY u.FirstName, u.LastName");
		}

		public async Task<int> CreateUserAsync(UserViewModel model)
		{
			try
			{
				// Kullanıcı adı ve e-posta kontrolü
				var existingUser = await GetUserByUserNameAsync(model.UserName);
				if (existingUser != null)
					throw new InvalidOperationException("Bu kullanıcı adı zaten kullanımda.");

				existingUser = await GetUserByEmailAsync(model.Email);
				if (existingUser != null)
					throw new InvalidOperationException("Bu e-posta adresi zaten kullanımda.");

				var user = new User
				{
					UserName = model.UserName,
					Email = model.Email,
					PasswordHash = HashPassword(model.Password),
					FirstName = model.FirstName,
					LastName = model.LastName,
					Phone = model.Phone,
					RoleId = model.RoleId,
					IsActive = model.IsActive
				};

				// Profil resmi varsa kaydet
				if (model.ProfileImageFile != null)
				{
					user.ProfileImage = await SaveProfileImageAsync(model.ProfileImageFile);
				}

				return await _userRepository.InsertAsync(user);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kullanıcı oluşturma hatası");
				throw;
			}
		}

		public async Task<bool> UpdateUserAsync(UserViewModel model)
		{
			try
			{
				var user = await _userRepository.GetByIdAsync(model.Id);
				if (user == null)
					return false;

				// Kullanıcı adı kontrolü (kendisi hariç)
				var existingUser = await GetUserByUserNameAsync(model.UserName);
				if (existingUser != null && existingUser.Id != model.Id)
					throw new InvalidOperationException("Bu kullanıcı adı zaten kullanımda.");

				// E-posta kontrolü (kendisi hariç)
				existingUser = await GetUserByEmailAsync(model.Email);
				if (existingUser != null && existingUser.Id != model.Id)
					throw new InvalidOperationException("Bu e-posta adresi zaten kullanımda.");

				user.UserName = model.UserName;
				user.Email = model.Email;
				user.FirstName = model.FirstName;
				user.LastName = model.LastName;
				user.Phone = model.Phone;
				user.RoleId = model.RoleId;
				user.IsActive = model.IsActive;
				user.UpdatedDate = DateTime.Now;

				// Şifre değiştirilecekse
				if (!string.IsNullOrEmpty(model.Password))
				{
					user.PasswordHash = HashPassword(model.Password);
				}

				// Yeni profil resmi varsa
				if (model.ProfileImageFile != null)
				{
					// Eski resmi sil
					if (!string.IsNullOrEmpty(user.ProfileImage))
					{
						DeleteProfileImage(user.ProfileImage);
					}
					user.ProfileImage = await SaveProfileImageAsync(model.ProfileImageFile);
				}

				return await _userRepository.UpdateAsync(user);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kullanıcı güncelleme hatası");
				throw;
			}
		}

		public async Task<bool> DeleteUserAsync(int id)
		{
			try
			{
				var user = await _userRepository.GetByIdAsync(id);
				if (user == null)
					return false;

				// Profil resmini sil
				if (!string.IsNullOrEmpty(user.ProfileImage))
				{
					DeleteProfileImage(user.ProfileImage);
				}

				return await _userRepository.DeleteAsync(id);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kullanıcı silme hatası");
				return false;
			}
		}

		public async Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword)
		{
			try
			{
				var user = await _userRepository.GetByIdAsync(userId);
				if (user == null)
					return false;

				if (!VerifyPassword(currentPassword, user.PasswordHash))
					return false;

				user.PasswordHash = HashPassword(newPassword);
				user.UpdatedDate = DateTime.Now;

				return await _userRepository.UpdateAsync(user);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Şifre değiştirme hatası");
				return false;
			}
		}

		public async Task<bool> ResetPasswordAsync(int userId, string newPassword)
		{
			try
			{
				var user = await _userRepository.GetByIdAsync(userId);
				if (user == null)
					return false;

				user.PasswordHash = HashPassword(newPassword);
				user.UpdatedDate = DateTime.Now;

				return await _userRepository.UpdateAsync(user);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Şifre sıfırlama hatası");
				return false;
			}
		}

		public async Task<bool> UpdateLastLoginAsync(int userId, string ipAddress)
		{
			try
			{
				using var connection = new SqliteConnection(_connectionString);
				await connection.ExecuteAsync(@"
                    UPDATE User 
                    SET LastLoginDate = @date, LastLoginIP = @ip 
                    WHERE Id = @id",
					new { date = DateTime.Now, ip = ipAddress, id = userId });

				return true;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Son giriş güncelleme hatası");
				return false;
			}
		}

		public async Task<IEnumerable<Role>> GetAllRolesAsync()
		{
			using var connection = new SqliteConnection(_connectionString);
			return await connection.QueryAsync<Role>(@"
                SELECT * FROM Role WHERE IsActive = 1 ORDER BY RoleName");
		}

		public async Task<ModulePermissions> GetUserPermissionsAsync(int userId)
		{
			try
			{
				using var connection = new SqliteConnection(_connectionString);
				var role = await connection.QueryFirstOrDefaultAsync<Role>(@"
                    SELECT r.* FROM Role r
                    INNER JOIN User u ON r.Id = u.RoleId
                    WHERE u.Id = @userId AND u.IsActive = 1 AND r.IsActive = 1",
					new { userId });

				if (role?.Permissions != null)
				{
					return JsonSerializer.Deserialize<ModulePermissions>(role.Permissions);
				}

				return new ModulePermissions();
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Kullanıcı yetkileri alınırken hata");
				return new ModulePermissions();
			}
		}

		public async Task<bool> HasPermissionAsync(int userId, string module, string action)
		{
			try
			{
				var permissions = await GetUserPermissionsAsync(userId);

				var modulePermission = module.ToLower() switch
				{
					"stok" => permissions.Stok,
					"cari" => permissions.Cari,
					"satis" => permissions.Satis,
					"alis" => permissions.Alis,
					"kasa" => permissions.Kasa,
					"raporlar" => permissions.Raporlar,
					"ayarlar" => permissions.Ayarlar,
					"kullanicilar" => permissions.Kullanicilar,
					"doviz" => permissions.Doviz,
					_ => new Permission()
				};

				return action.ToLower() switch
				{
					"view" => modulePermission.CanView,
					"create" => modulePermission.CanCreate,
					"edit" => modulePermission.CanEdit,
					"delete" => modulePermission.CanDelete,
					"export" => modulePermission.CanExport,
					_ => false
				};
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Yetki kontrolü hatası");
				return false;
			}
		}

		// Yardımcı metodlar
		private string HashPassword(string password)
		{
			using var sha256 = SHA256.Create();
			var salt = "KTSWeb2024!"; // Gerçek uygulamada rastgele salt kullanın
			var saltedPassword = password + salt;
			var hash = sha256.ComputeHash(Encoding.UTF8.GetBytes(saltedPassword));
			return Convert.ToBase64String(hash);
		}

		private bool VerifyPassword(string password, string hash)
		{
			return HashPassword(password) == hash;
		}

		private async Task<string> SaveProfileImageAsync(IFormFile imageFile)
		{
			var uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "uploads", "profiles");
			Directory.CreateDirectory(uploadsFolder);

			var fileName = $"{Guid.NewGuid()}{Path.GetExtension(imageFile.FileName)}";
			var filePath = Path.Combine(uploadsFolder, fileName);

			using var stream = new FileStream(filePath, FileMode.Create);
			await imageFile.CopyToAsync(stream);

			return $"/uploads/profiles/{fileName}";
		}

		private void DeleteProfileImage(string imagePath)
		{
			try
			{
				if (!string.IsNullOrEmpty(imagePath))
				{
					var fullPath = Path.Combine(_webHostEnvironment.WebRootPath, imagePath.TrimStart('/'));
					if (File.Exists(fullPath))
					{
						File.Delete(fullPath);
					}
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Profil resmi silinirken hata: {ImagePath}", imagePath);
			}
		}
	}
}
