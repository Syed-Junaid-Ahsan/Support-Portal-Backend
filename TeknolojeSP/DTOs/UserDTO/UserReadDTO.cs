namespace TeknolojeSP.DTO.UserDTO
{
    public class UserReadDTO
    {
        public int Id { get; set; }

        public string FirstName { get; set; }
        public string LastName { get; set; }
        public string? Email { get; set; }
        public string? Phone { get; set; }
        public bool Status { get; set; }
        public string? CreatedAt { get; set; }
        public int RoleId { get; set; }
        public string? RoleName { get; set; }

        //public int GroupId { get; set; }
        public string? GroupName { get; set; }

        public int OrganizationId { get; set; }
        public string? OrganizationName { get; set; }

    }
}
