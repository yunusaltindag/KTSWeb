using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;

namespace KTSWeb.Services
{
	public interface IUserService
	{
		Task<User> AuthenticateAsync(string userNameOrEmail, string password);
		Task<User> GetUserByIdAsync(int id);
		Task<User> GetUserByUserNameAsync(string userName);
		Task<User> GetUserByEmailAsync(string email);
		Task<IEnumerable<User>> GetAllUsersAsync();
		Task<int> CreateUserAsync(UserViewModel model);
		Task<bool> UpdateUserAsync(UserViewModel model);
		Task<bool> DeleteUserAsync(int id);
		Task<bool> ChangePasswordAsync(int userId, string currentPassword, string newPassword);
		Task<bool> ResetPasswordAsync(int userId, string newPassword);
		Task<bool> UpdateLastLoginAsync(int userId, string ipAddress);
		Task<IEnumerable<Role>> GetAllRolesAsync();
		Task<ModulePermissions> GetUserPermissionsAsync(int userId);
		Task<bool> HasPermissionAsync(int userId, string module, string action);
	}
}
