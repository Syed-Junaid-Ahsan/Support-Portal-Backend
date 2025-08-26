using System.Text.Json.Serialization;

namespace TeknolojeSP.DTOs.GroupDTO
{
    public class CreateOrUpdateGroupDTO
    {
        public string Name { get; set; }
        public List<ReadClientDto> Clients { get; set; }
        public int ProjectId { get; set; }
        public List<ResourceDTO> ResourceOwners { get; set; }
        public List<ResourceDTO> Resources { get; set; }
    }

    public class ReadGroupDTO
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public List<ReadClientDto> Clients { get; set; }
        public int ProjectId { get; set; }
        public string ProjectName { get; set; }
        public List<ResourceDTO> ResourceOwners { get; set; }
        public List<ResourceDTO> Resources { get; set; }
    }

    public class ReadClientDto 
    {
        public int id { get; set; }
        public string name { get; set; } = null!;

    }

    public class ResourceDTO
    {
        public int id { get; set; }
        public string? name { get; set; }
    }
}
