using System.ComponentModel.DataAnnotations;

namespace TeknolojeSP.DTOs.CommentDTO
{
    public class CommentCreateDTO
    {
      
        public int userId { get; set; }
        [Required]
        public int TicketId { get; set; }
        public string? messages { get; set; } 
        public List<IFormFile>? attachments { get; set; }
    }
}
