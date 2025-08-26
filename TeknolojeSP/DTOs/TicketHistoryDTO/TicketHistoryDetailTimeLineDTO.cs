namespace TeknolojeSP.DTOs.TicketHistoryDTO
{
    public class TicketHistoryDetailTimeLineDTO
    {
        public string Action { get; set; } = null!;
        public string ActionDetail { get; set; } = null!;
        public DateTimeOffset UpdatedDate { get; set; }

    }
}
