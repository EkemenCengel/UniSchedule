using System.ComponentModel.DataAnnotations;
using Entities;
using Entities.Enums;

namespace API.DTOs
{
    public record ConstraintDefinitionDto(
        int Id,
        string Code,
        string Name,
        string? Description,
        string Scope,
        string DefaultType,
        bool CanToggle,
        short? DefaultWeight,
        string Category,
        string? ParamSchema,
        int InstanceCount
    );

    public class ConstraintDefinitionCreateDto
    {
        [Required, MaxLength(50)]
        public string Code { get; set; } = string.Empty;

        [Required, MaxLength(200)]
        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        [Required]
        public ConstraintScope Scope { get; set; } = ConstraintScope.University;

        [Required]
        public ConstraintType DefaultType { get; set; } = ConstraintType.Hard;

        public bool CanToggle { get; set; }

        public short? DefaultWeight { get; set; }

        [Required]
        public ConstraintCategory Category { get; set; } = ConstraintCategory.Schedule;

        public string? ParamSchema { get; set; }
    }

    public static class ConstraintDefinitionMapping
    {
        public static ConstraintDefinitionDto ToDto(this ConstraintDefinition entity)
        {
            return new ConstraintDefinitionDto(
                entity.Id,
                entity.Code,
                entity.Name,
                entity.Description,
                entity.Scope.ToString(),
                entity.DefaultType.ToString(),
                entity.CanToggle,
                entity.DefaultWeight,
                entity.Category.ToString(),
                entity.ParamSchema,
                entity.Instances?.Count ?? 0
            );
        }

        public static void UpdateFromDto(this ConstraintDefinition entity, ConstraintDefinitionCreateDto dto)
        {
            entity.Code = dto.Code;
            entity.Name = dto.Name;
            entity.Description = dto.Description;
            entity.Scope = dto.Scope;
            entity.DefaultType = dto.DefaultType;
            entity.CanToggle = dto.CanToggle;
            entity.DefaultWeight = dto.DefaultWeight;
            entity.Category = dto.Category;
            entity.ParamSchema = dto.ParamSchema;
        }
    }
}
