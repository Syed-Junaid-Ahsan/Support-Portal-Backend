using System.ComponentModel.DataAnnotations;

namespace TeknolojeSP.DTOs.RoleDTO {
    public class CreateOrUpdateRoleDTO {
        public int? Id { get; set; }

        [Required(ErrorMessage = "Name is required.")]
        [MinLength(1, ErrorMessage = "Name cannot be empty.")]
        public string? Name { get; set; }

        // [Required(ErrorMessage = "PermissionIds are required.")]
        // [MinLength(1, ErrorMessage = "At least one PermissionId must be provided.")]
        public List<int> PermissionIds { get; set; } = new();

        //[Required(ErrorMessage = "Permissions are required.")]
        //[MinLength(1, ErrorMessage = "At least one permission must be provided.")]
        public List<CreateOrUpdatePermissionDTO> Permissions { get; set; } = new();
    }

    public class CreateOrUpdatePermissionDTO {
        public int? Id { get; set; }
        public string? Name { get; set; }
    }
}
