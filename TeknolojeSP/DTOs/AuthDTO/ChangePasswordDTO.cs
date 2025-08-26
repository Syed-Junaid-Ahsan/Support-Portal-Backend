using System.ComponentModel.DataAnnotations;

namespace TeknolojeSP.DTO.AuthDTO
{
    public class ChangePasswordDTO
    {
        public string CurrentPassword { get; set; }
        public string NewPassword { get; set; }

        [Compare("NewPassword", ErrorMessage = "NewPassword and ConfirmPassword must match.")]
        public string ConfirmPassword { get; set; }

    }
}
