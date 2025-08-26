namespace TeknolojeSP.DTOs.AdminDashboardDTO
{
    public class GroupDashboardDTO
    {
        public int groupId { get; set; }

        public string groupName { get; set; } = null!;

        public int? totalTickets { get; set; }

        public string avgCompletionTimeHhmmss { get; set; } = null!;

        public string longestTicketTimeHhmmss { get; set; } = null!;
        public string ticketCode { get; set; } = null!;

        public int? reopenedCount { get; set; }

        public int? pendingTickets { get; set; }
    }
}
