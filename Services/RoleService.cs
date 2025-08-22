using Dapper;
using KTSWeb.Data;
using KTSWeb.Models.Entities;
using KTSWeb.Models.ViewModels;
using Microsoft.Data.Sqlite;
using System.Text.Json;




	namespace KTSWeb.Services
	{
	

		public class RoleService : IRoleService
		{
			private readonly IRepository<Role> _roleRepository;
			private readonly string _connectionString;
			private readonly ILogger<RoleService> _logger;

			public RoleService(
				IRepository<Role> roleRepository,
				string connectionString,
				ILogger<RoleService> logger)
			{
				_roleRepository = roleRepository;
				_connectionString = connectionString;
				_logger = logger;
			}

			public async Task<IEnumerable<Role>> GetAllRolesAsync()
			{
				using var connection = new SqliteConnection(_connectionString);
				return await connection.QueryAsync<Role>(@"
                SELECT r.*, COUNT(u.Id) as UserCount
                FROM Role r
                LEFT JOIN User u ON r.Id = u.RoleId AND u.IsActive = 1
                GROUP BY r.Id
                ORDER BY r.RoleName");
			}

			public async Task<Role> GetRoleByIdAsync(int id)
			{
				return await _roleRepository.GetByIdAsync(id);
			}

			public async Task<int> CreateRoleAsync(RoleViewModel model)
			{
				try
				{
					// Rol adı kontrolü
					using var connection = new SqliteConnection(_connectionString);
					var existingRole = await connection.QueryFirstOrDefaultAsync<Role>(
						"SELECT * FROM Role WHERE RoleName = @roleName",
						new { roleName = model.RoleName });

					if (existingRole != null)
						throw new InvalidOperationException("Bu rol adı zaten kullanımda.");

					var permissions = MapToModulePermissions(model.Permissions);
					var permissionsJson = JsonSerializer.Serialize(permissions);

					var role = new Role
					{
						RoleName = model.RoleName,
						Description = model.Description ?? "",
						Color = model.Color,
						Icon = model.Icon,
						IsActive = model.IsActive,
						Permissions = permissionsJson
					};

					return await _roleRepository.InsertAsync(role);
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Rol oluşturma hatası");
					throw;
				}
			}

			public async Task<bool> UpdateRoleAsync(RoleViewModel model)
			{
				try
				{
					var role = await _roleRepository.GetByIdAsync(model.Id);
					if (role == null)
						return false;

					// Rol adı kontrolü (kendisi hariç)
					using var connection = new SqliteConnection(_connectionString);
					var existingRole = await connection.QueryFirstOrDefaultAsync<Role>(
						"SELECT * FROM Role WHERE RoleName = @roleName AND Id != @id",
						new { roleName = model.RoleName, id = model.Id });

					if (existingRole != null)
						throw new InvalidOperationException("Bu rol adı zaten kullanımda.");

					var permissions = MapToModulePermissions(model.Permissions);
					var permissionsJson = JsonSerializer.Serialize(permissions);

					role.RoleName = model.RoleName;
					role.Description = model.Description ?? "";
					role.Color = model.Color;
					role.Icon = model.Icon;
					role.IsActive = model.IsActive;
					role.Permissions = permissionsJson;

					return await _roleRepository.UpdateAsync(role);
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Rol güncelleme hatası");
					throw;
				}
			}

			public async Task<bool> DeleteRoleAsync(int id)
			{
				try
				{
					// Rol silinebilir mi kontrol et
					if (!await CanDeleteRoleAsync(id))
						return false;

					return await _roleRepository.DeleteAsync(id);
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Rol silme hatası");
					return false;
				}
			}

			public async Task<bool> CanDeleteRoleAsync(int id)
			{
				try
				{
					using var connection = new SqliteConnection(_connectionString);

					// Bu role sahip kullanıcı var mı?
					var userCount = await connection.QueryFirstOrDefaultAsync<int>(
						"SELECT COUNT(*) FROM User WHERE RoleId = @id AND IsActive = 1",
						new { id });

					return userCount == 0;
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Rol silme kontrolü hatası");
					return false;
				}
			}

			public async Task<ModulePermissions> GetRolePermissionsAsync(int roleId)
			{
				try
				{
					var role = await _roleRepository.GetByIdAsync(roleId);
					if (role?.Permissions != null)
					{
						return JsonSerializer.Deserialize<ModulePermissions>(role.Permissions);
					}

					return new ModulePermissions();
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Rol yetkileri alınırken hata");
					return new ModulePermissions();
				}
			}

			public async Task<bool> SetRolePermissionsAsync(int roleId, ModulePermissions permissions)
			{
				try
				{
					var role = await _roleRepository.GetByIdAsync(roleId);
					if (role == null)
						return false;

					role.Permissions = JsonSerializer.Serialize(permissions);
					return await _roleRepository.UpdateAsync(role);
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Rol yetkileri ayarlanırken hata");
					return false;
				}
			}

			// Yardımcı metodlar
			public ModulePermissions MapToModulePermissions(ModulePermissionsViewModel viewModel)
			{
				return new ModulePermissions
				{
					Stok = MapToPermission(viewModel.Stok),
					Cari = MapToPermission(viewModel.Cari),
					Satis = MapToPermission(viewModel.Satis),
					Alis = MapToPermission(viewModel.Alis),
					Kasa = MapToPermission(viewModel.Kasa),
					Raporlar = MapToPermission(viewModel.Raporlar),
					Ayarlar = MapToPermission(viewModel.Ayarlar),
					Kullanicilar = MapToPermission(viewModel.Kullanicilar),
					Doviz = MapToPermission(viewModel.Doviz)
				};
			}

			private Permission MapToPermission(PermissionViewModel viewModel)
			{
				return new Permission
				{
					CanView = viewModel.CanView,
					CanCreate = viewModel.CanCreate,
					CanEdit = viewModel.CanEdit,
					CanDelete = viewModel.CanDelete,
					CanExport = viewModel.CanExport
				};
			}

			public ModulePermissionsViewModel MapToViewModel(ModulePermissions permissions)
			{
				return new ModulePermissionsViewModel
				{
					Stok = MapToPermissionViewModel(permissions.Stok),
					Cari = MapToPermissionViewModel(permissions.Cari),
					Satis = MapToPermissionViewModel(permissions.Satis),
					Alis = MapToPermissionViewModel(permissions.Alis),
					Kasa = MapToPermissionViewModel(permissions.Kasa),
					Raporlar = MapToPermissionViewModel(permissions.Raporlar),
					Ayarlar = MapToPermissionViewModel(permissions.Ayarlar),
					Kullanicilar = MapToPermissionViewModel(permissions.Kullanicilar),
					Doviz = MapToPermissionViewModel(permissions.Doviz)
				};
			}

			private PermissionViewModel MapToPermissionViewModel(Permission permission)
			{
				return new PermissionViewModel
				{
					CanView = permission.CanView,
					CanCreate = permission.CanCreate,
					CanEdit = permission.CanEdit,
					CanDelete = permission.CanDelete,
					CanExport = permission.CanExport
				};
			}
		}
	}
