using System.ComponentModel.DataAnnotations;

namespace Entities
{
    public class ActivityLog : BaseEntity
    {
        [Required]
        [MaxLength(100)]
        public string EntityType { get; set; } = string.Empty;

        [Required]
        [MaxLength(500)]
        public string Message { get; set; } = string.Empty;

        [MaxLength(50)]
        public string ActivityType { get; set; } = string.Empty;

        [MaxLength(450)]
        public string? UserId { get; set; }

        /// <summary>Username snapshot (UserId GUID'inden ayrı; UI'da arama/listeleme için).</summary>
        [MaxLength(100)]
        public string? Username { get; set; }

        public int? DepartmentId { get; set; }

        /// <summary>Audit severity: Info, Warning, Error (security event'leri için).</summary>
        [MaxLength(20)]
        public string Severity { get; set; } = "Info";

        /// <summary>İstek atılan IP — security/forensic için. Proxy arkasındaysa X-Forwarded-For.</summary>
        [MaxLength(64)]
        public string? IpAddress { get; set; }

        /// <summary>Login fail, 403 forbid, vs. başarı/başarısız ayrımı.</summary>
        public bool Success { get; set; } = true;
    }
}
