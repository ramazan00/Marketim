using Marketim.Data;

namespace Marketim.Services
{
    public static class AuditService
    {
        public static void Write(long? userId, string action, string? entity = null, string? entityId = null, string? detailJson = null)
            => AuditRepo.Insert(userId, action, entity, entityId, detailJson);
    }
}
