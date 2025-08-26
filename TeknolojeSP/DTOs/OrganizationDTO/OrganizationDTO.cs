using TeknolojeSP.Models;

namespace TeknolojeSP.DTOs.OrganizationDTO
{
    public class OrganizationDTO
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
        public string? Location { get; set; }
        public List<OrganizationMembersDTO> Users { get; set; } = new List<OrganizationMembersDTO>();
    }

    public class OrganizationMembersDTO 
    {
        public int Id { get; set; }
        public string Name { get; set; } = null!;
    }
}
