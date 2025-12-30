namespace Marketim.Services
{
    public static class PermissionService
    {
        public static bool Has(string key) => AuthService.HasPermission(key);
    }
}
