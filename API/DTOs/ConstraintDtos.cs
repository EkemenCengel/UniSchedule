using System.ComponentModel.DataAnnotations;
using Entities;
using Entities.Enums;

namespace API.DTOs
{
    public record ConstraintDto(
        int Id,
        string Code,
        string Name,
        string Description,
        string Type,
        string Scope,
        string Category,
        int Weight,
        bool IsActive,
        bool IsBuiltIn
    );

    public class ConstraintCreateDto
    {
        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        [MaxLength(500)]
        public string Description { get; set; } = string.Empty;

        [Required]
        public ConstraintType Type { get; set; }

        [Range(1, 100)]
        public int Weight { get; set; } = 50;

        public bool IsActive { get; set; } = true;
    }

    public static class ConstraintMapping
    {
        public static ConstraintDto ToDto(this Constraint entity)
        {
            return new ConstraintDto(
                entity.Id,
                entity.Code,
                entity.Name,
                entity.Description,
                entity.Type.ToString(),
                entity.Scope.ToString(),
                entity.Category.ToString(),
                entity.Weight,
                entity.IsActive,
                entity.IsBuiltIn
            );
        }

        public static void UpdateFromDto(this Constraint entity, ConstraintCreateDto dto)
        {
            entity.Name = dto.Name;
            entity.Description = dto.Description;
            entity.Type = dto.Type;
            entity.Weight = dto.Weight;
            entity.IsActive = dto.IsActive;
        }
    }
}
