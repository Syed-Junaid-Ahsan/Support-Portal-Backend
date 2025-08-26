using System.ComponentModel.DataAnnotations;

namespace TeknolojeSP.DTO.AuthDTO
{
    public class RegisterDTO
    {
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public bool Status { get; set; }
        public int RoleId { get; set; }

        public string FirstName { get; set; }
        public string LastName { get; set; }

        //[Range(1, int.MaxValue, ErrorMessage = "Designation is required.")]
        //public int DesignationId { get; set; }
        //public bool IsActive { get; set; }
    }
}
