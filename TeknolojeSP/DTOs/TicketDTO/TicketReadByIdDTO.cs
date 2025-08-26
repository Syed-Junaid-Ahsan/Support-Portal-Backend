namespace TeknolojeSP.DTOs.TicketDTO
{
    public class TicketReadByIdDTO
    {
        public int Id { get; set; }
        public string TicketCode { get; set; } = null!;
        public string projectName { get; set; } = null!;
        public string priority { get; set; } = null!;
        public string status { get; set; } = null!;
        public string description { get; set; } = null!;
        public int? workingHours { get; set; }
        public int ticketSubmittedBy { get; set; }
        public List<CurrentlyAtUserDTO> currentlyAt { get; set; } = null!;
        public List<UserDropDownDTO> availableUsers { get; set; } = null!;
        // public List<string> currentlyAt { get; set; } = null!;
        public List<AttachmentReadByIdDTO> Attachments { get; set; } = new List<AttachmentReadByIdDTO>();
    }

    public class AttachmentReadByIdDTO
    {
        public int AttachmentsIds { get; set; }
        public string AttachmentsPath { get; set; }
    }
    public class CurrentlyAtUserDTO
    {
        public int UserId { get; set; }
        public string UserName { get; set; } = null!;
    }
    public class UserDropDownDTO
    {
        public int UserId { get; set; }
        public string UserName { get; set; } = null!;
    }
}
