using Entities;
using Entities.Enums;

namespace API.DTOs
{
    public record NotificationDto(
        int Id,
        string UserId,
        string Type,
        string Title,
        string Message,
        int? RelatedScenarioId,
        string? RelatedEntityType,
        int? RelatedEntityId,
        bool IsRead,
        DateTime CreatedAt
    );

    public static class NotificationMapping
    {
        public static NotificationDto ToDto(this Notification entity)
        {
            return new NotificationDto(
                entity.Id,
                entity.UserId,
                entity.Type.ToString(),
                entity.Title,
                entity.Message,
                entity.RelatedScenarioId,
                entity.RelatedEntityType,
                entity.RelatedEntityId,
                entity.IsRead,
                entity.CreatedAt
            );
        }
    }
}
