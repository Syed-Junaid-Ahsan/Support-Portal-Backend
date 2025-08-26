namespace TeknolojeSP.DTOs.TicketHistoryDTO
{
    public class TicketHistoryDetailsDTO
    {
        public string SubmittedBy { get; set; } = null!;
        public DateTimeOffset SubmittedDate { get; set; }
        public DateTimeOffset LastUpdated { get; set; }
        
    }
}
