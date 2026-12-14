namespace API.Security
{
    public static class AppRoles
    {
        public const string Root = "Root";
        public const string SuperAdmin = "SuperAdmin";
        public const string DepartmentCoordinator = "DepartmentCoordinator";
        public const string Instructor = "Instructor";
        public const string Assistant = "Assistant";
        // Sweep #12 — sadece kendi grup schedule'ını okuyabilen, şifresiz öğrenci rolü.
        public const string Student = "Student";

        // Backward-compatible aliases for existing policies and code paths.
        public const string Admin = SuperAdmin;
        public const string DepartmentHead = DepartmentCoordinator;

        public static readonly string[] Ordered = [Root, SuperAdmin, DepartmentCoordinator, Instructor, Assistant, Student];

        public static string Normalize(string? role)
        {
            return role?.Trim() switch
            {
                null or "" => string.Empty,
                Admin => SuperAdmin,
                DepartmentHead => DepartmentCoordinator,
                _ => role.Trim()
            };
        }
    }
}
