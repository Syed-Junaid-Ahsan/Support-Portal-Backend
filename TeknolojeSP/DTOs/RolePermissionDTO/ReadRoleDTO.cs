namespace TeknolojeSP.DTOs.RolePermissionDTO {
    public class ReadRoleDTO {
        public int? Id { get; set; }
        public string? Name { get; set; }
        public List<ReadPermissionDTO> Permissions { get; set; } = new();
    }

    public class ReadPermissionDTO {
        public int? Id { get; set; }
        public string? Name { get; set; }

    }
}
