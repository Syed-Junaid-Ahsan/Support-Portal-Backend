namespace TeknolojeSP.DTO.UserDTO
{
    public class UserDTO
    {
        public int Id { get; set; }
        public string FirstName { get; set; }
        public string LastName { get; set; }
        
        public string Email { get; set; }
        public string Phone { get; set; }
        public string Role { get; set; }
        public string CreatedAt { get; set; }
        public string LastLogin { get; set; }
        public int SessionId { get; set; }
        public string Jti { get; set; }
        public List<string> Permissions { get; set; } = new();
    }
}
