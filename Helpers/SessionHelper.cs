using Microsoft.AspNetCore.Mvc;

namespace KTSWeb.Helpers
{
	public static class SessionHelper
	{
		// Session anahtarları
		public const string USER_ID = "UserId";
		public const string USER_NAME = "UserName";
		public const string FULL_NAME = "FullName";
		public const string EMAIL = "Email";
		public const string ROLE_ID = "RoleId";
		public const string ROLE_NAME = "RoleName";
		public const string PROFILE_IMAGE = "ProfileImage";

		// Kullanıcı bilgilerini session'a kaydet
		public static void SetUserSession(this ISession session, Models.Entities.User user)
		{
			session.SetInt32(USER_ID, user.Id);
			session.SetString(USER_NAME, user.UserName);
			session.SetString(FULL_NAME, user.FullName);
			session.SetString(EMAIL, user.Email);
			session.SetInt32(ROLE_ID, user.RoleId);

			if (user.Role != null)
			{
				session.SetString(ROLE_NAME, user.Role.RoleName);
			}

			if (!string.IsNullOrEmpty(user.ProfileImage))
			{
				session.SetString(PROFILE_IMAGE, user.ProfileImage);
			}
		}

		// Kullanıcı ID'sini al
		public static int? GetUserId(this ISession session)
		{
			return session.GetInt32(USER_ID);
		}

		// Kullanıcı adını al
		public static string GetUserName(this ISession session)
		{
			return session.GetString(USER_NAME);
		}

		// Tam adı al
		public static string GetFullName(this ISession session)
		{
			return session.GetString(FULL_NAME);
		}

		// E-posta al
		public static string GetEmail(this ISession session)
		{
			return session.GetString(EMAIL);
		}

		// Rol ID'sini al
		public static int? GetRoleId(this ISession session)
		{
			return session.GetInt32(ROLE_ID);
		}

		// Rol adını al
		public static string GetRoleName(this ISession session)
		{
			return session.GetString(ROLE_NAME);
		}

		// Profil resmini al
		public static string GetProfileImage(this ISession session)
		{
			return session.GetString(PROFILE_IMAGE);
		}

		// Kullanıcı giriş yapmış mı?
		public static bool IsUserLoggedIn(this ISession session)
		{
			return session.GetUserId().HasValue;
		}

		// Session'ı temizle
		public static void ClearUserSession(this ISession session)
		{
			session.Remove(USER_ID);
			session.Remove(USER_NAME);
			session.Remove(FULL_NAME);
			session.Remove(EMAIL);
			session.Remove(ROLE_ID);
			session.Remove(ROLE_NAME);
			session.Remove(PROFILE_IMAGE);
		}

		// Kullanıcı bilgilerini güncelle
		public static void UpdateUserSession(this ISession session, string fullName, string email, string profileImage = null)
		{
			session.SetString(FULL_NAME, fullName);
			session.SetString(EMAIL, email);

			if (!string.IsNullOrEmpty(profileImage))
			{
				session.SetString(PROFILE_IMAGE, profileImage);
			}
		}
	}
}

