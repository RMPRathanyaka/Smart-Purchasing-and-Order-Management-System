using SmartPurchasingSystem.Models;

namespace SmartPurchasingSystem.Services
{
    public static class SessionManager
    {
        public static User? CurrentUser { get; set; }

        public static bool IsLoggedIn => CurrentUser != null;
        public static bool IsAdmin => CurrentUser != null && CurrentUser.Role == "Admin";
        public static bool IsCustomer => CurrentUser != null && CurrentUser.Role == "Customer";

        public static void Clear()
        {
            CurrentUser = null;
        }
    }
}
