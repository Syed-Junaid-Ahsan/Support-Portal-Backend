namespace TeknolojeSP.DTOs.TicketDTO
{
    public class TicketReadDTO
    {
        public int Id { get; set; }
        public string TicketCode { get; set; } = null!;
        public string projectName { get; set; } = null!;
        public string priority { get; set; } = null!;
        public string status { get; set; } = null!;
        public string description { get; set; } = null!;
        public int? workingHours { get; set; }
        public int ticketSubmittedBy { get; set; }
        public DateTimeOffset createdAt { get; set; }
        public List<string> currentlyAt { get; set; } = null!;
        public List<AttachmentReadDTO> Attachments { get; set; } = new List<AttachmentReadDTO>();

    }

    public class AttachmentReadDTO 
    {
        public int AttachmentsIds { get; set; }
        public string AttachmentsPath { get; set; } 
    }
}
