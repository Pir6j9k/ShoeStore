using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace ShoeStore.Helpers
{
    public static class CurrentUser
    {
        // Тип сущности и имена свойств возьмите из подсказки IntelliSense вашей модели
        public static User User { get; private set; }

        public static bool IsAuthorized => User != null;

        public static string FullName => User == null ? "Гость" : User.FullName;

        public static string RoleName => User?.Role?.RoleName;

        public static bool IsAdmin => RoleName == RolesNames.Administrator;

        public static bool IsManager => RoleName == RolesNames.Manager;

        // Поиск, сортировка, фильтрация и заказы: менеджер и администратор
        public static bool CanSearchAndSort => IsAdmin || IsManager;

        public static void Login(User user)
        {
            User = user;
        }

        public static void Clear()
        {
            User = null;
        }
    }
    public static class RolesNames
    {
        public const string Administrator = "Администратор";
        public const string Manager = "Менеджер";
        public const string Client = "Авторизованные клиент";
    }
}
