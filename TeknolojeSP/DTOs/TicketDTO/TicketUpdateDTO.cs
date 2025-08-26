namespace TeknolojeSP.DTOs.TicketDTO
{
    public class TicketUpdateDTO
    {
        public int id { get; set; } 
        public string priority { get; set; } = null!;
        public string status { get; set; } = null!;
        public string description { get; set; } = null!;
        public int projectId { get; set; }

        public int? workingHours { get; set; } = 0;
        public List<int> retainedAttachmentIds { get; set; } = new(); 
        public List<IFormFile>? filePath { get; set; }
    }
}
