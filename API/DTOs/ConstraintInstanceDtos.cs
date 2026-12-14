using System.ComponentModel.DataAnnotations;
using Entities;
using Entities.Enums;

namespace API.DTOs
{
    public record ConstraintParamDto(int Id, string Key, string Value);

    public record ConstraintInstanceDto(
        int Id,
        int DefinitionId,
        string DefinitionCode,
        string DefinitionName,
        int TermId,
        string TermName,
        int? ScopeEntityId,
        string? OverrideType,
        short? OverrideWeight,
        bool IsActive,
        IEnumerable<ConstraintParamDto> Parameters
    );

    public class ConstraintInstanceCreateDto
    {
        [Range(1, int.MaxValue, ErrorMessage = "Kısıt tanımı seçimi zorunludur.")]
        public int DefinitionId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Dönem seçimi zorunludur.")]
        public int TermId { get; set; }

        public int? ScopeEntityId { get; set; }

        public ConstraintType? OverrideType { get; set; }

        public short? OverrideWeight { get; set; }

        public bool IsActive { get; set; } = true;

        public List<ConstraintParamCreateDto> Parameters { get; set; } = new();
    }

    public class ConstraintParamCreateDto
    {
        [Required, MaxLength(50)]
        public string ParamKey { get; set; } = string.Empty;

        [Required, MaxLength(500)]
        public string ParamValue { get; set; } = string.Empty;
    }

    public class ConstraintInstanceUpdateDto
    {
        public int? ScopeEntityId { get; set; }
        public ConstraintType? OverrideType { get; set; }
        public short? OverrideWeight { get; set; }
        public bool IsActive { get; set; } = true;
    }

    public static class ConstraintInstanceMapping
    {
        public static ConstraintInstanceDto ToDto(this ConstraintInstance entity)
        {
            return new ConstraintInstanceDto(
                entity.Id,
                entity.DefinitionId,
                entity.Definition?.Code ?? string.Empty,
                entity.Definition?.Name ?? string.Empty,
                entity.TermId,
                entity.Term?.Name ?? string.Empty,
                entity.ScopeEntityId,
                entity.OverrideType?.ToString(),
                entity.OverrideWeight,
                entity.IsActive,
                entity.Parameters?.Select(p => new ConstraintParamDto(p.Id, p.ParamKey, p.ParamValue)) ?? Enumerable.Empty<ConstraintParamDto>()
            );
        }

        public static void UpdateFromDto(this ConstraintInstance entity, ConstraintInstanceUpdateDto dto)
        {
            entity.ScopeEntityId = dto.ScopeEntityId;
            entity.OverrideType = dto.OverrideType;
            entity.OverrideWeight = dto.OverrideWeight;
            entity.IsActive = dto.IsActive;
        }
    }
}
