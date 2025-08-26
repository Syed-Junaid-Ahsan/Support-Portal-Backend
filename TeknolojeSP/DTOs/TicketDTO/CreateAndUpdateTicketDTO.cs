using System.ComponentModel.DataAnnotations;

namespace TeknolojeSP.DTOs.TicketDTO
{
    public class CreateAndUpdateTicketDTO
    {
        public int id { get; set; }
        [Required]
        public int  projectId { get; set; }
        [Required]
        public string priority { get; set; } =  null!;
        [Required]
        public string status { get; set; } = null!;
        [Required]
        public string description { get; set; } = null!;
        public int? workingHours { get; set; } = 0;
        public List<IFormFile>? FilePath { get; set; }
    }
}
