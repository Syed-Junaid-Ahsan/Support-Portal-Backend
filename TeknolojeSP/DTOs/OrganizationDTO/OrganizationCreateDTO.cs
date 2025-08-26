namespace TeknolojeSP.DTOs.OrganizationDTO
{
    public class OrganizationCreateDTO
    {
        public string Name { get; set; } = null!;
        public string? Location { get; set; }
        public List<int> userIds { get; set; } = new();
    }
}
