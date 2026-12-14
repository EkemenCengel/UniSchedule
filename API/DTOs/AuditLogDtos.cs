namespace API.DTOs
{
    public record AuditLogDto(
        int Id,
        DateTime CreatedAt,
        string ActivityType,
        string EntityType,
        string Message,
        string? Username,
        string? UserId,
        int? DepartmentId,
        string Severity,
        string? IpAddress,
        bool Success
    );

    public static class AuditLogMapping
    {
        public static AuditLogDto ToDto(this Entities.ActivityLog entity)
        {
            return new AuditLogDto(
                entity.Id,
                entity.CreatedAt,
                entity.ActivityType,
                entity.EntityType,
                entity.Message,
                entity.Username,
                entity.UserId,
                entity.DepartmentId,
                entity.Severity,
                entity.IpAddress,
                entity.Success
            );
        }
    }
}
