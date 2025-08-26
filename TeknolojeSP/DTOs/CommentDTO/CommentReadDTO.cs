using TeknolojeSP.Models;

namespace TeknolojeSP.DTOs.CommentDTO
{
    public class CommentReadDTO
    {
        public int commentId { get; set; }
        public int userId { get; set; }
        public string  userName { get; set; } = null!;
        public string? messages { get; set; } = null!;
        public string timestamp { get; set; } = null!;
        public virtual ICollection<CommentAttachmentDTO> CommentAttachments { get; set; } = new List<CommentAttachmentDTO>();
    }
    public class CommentAttachmentDTO
    {
        public int Id { get; set; }
        public string FileName { get; set; } = string.Empty;
        public string attachments { get; set; } = string.Empty;
    }
}
