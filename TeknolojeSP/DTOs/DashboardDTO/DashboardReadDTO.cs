namespace TeknolojeSP.DTOs.DashboardDTO
{
    public class DashboardReadDTO
    {
        public int TicketId { get; set; }
        public string ProjectName { get; set; } = null!;
        public string TicketStatus { get; set; } = null!;
        public string TicketPriority { get; set; } = null!;
        public string TicketDescription { get; set; } = null!;
        public string TicketSubmittedBy { get; set; } = null!;
        public int? workingHours { get; set; }
        public int? StuckTime { get; set; }
    }
}
