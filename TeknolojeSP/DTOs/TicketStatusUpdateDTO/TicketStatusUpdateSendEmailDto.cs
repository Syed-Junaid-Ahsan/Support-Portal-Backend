namespace TeknolojeSP.DTOs.TicketStatusUpdateDTO
{
    public class TicketStatusUpdateSendEmailDto
    {
        public int ToUserId { get; set; }
        public string ActionDetail { get; set; } = string.Empty;
    }
}
