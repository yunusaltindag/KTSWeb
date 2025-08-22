using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;

namespace KTSWeb.Services
{
	public interface IRoleService
	{
		Task<IEnumerable<Role>> GetAllRolesAsync();
		Task<Role> GetRoleByIdAsync(int id);
		Task<int> CreateRoleAsync(RoleViewModel model);
		Task<bool> UpdateRoleAsync(RoleViewModel model);
		Task<bool> DeleteRoleAsync(int id);
		Task<bool> CanDeleteRoleAsync(int id);
		Task<ModulePermissions> GetRolePermissionsAsync(int roleId);
		Task<bool> SetRolePermissionsAsync(int roleId, ModulePermissions permissions);
	}
}
