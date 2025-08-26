namespace TeknolojeSP.DTOs.AdminDashboardDTO
{
    public class AdminDashboardDTO
    {
        public string groupName { get; set; } = null!;
        public int? totalTickets { get; set; }
        public string avgCompletionTimeHhmmss { get; set; } = null!;
        public string longestTicketTimeHhmmss { get; set; } = null!;
        public int? reopenedCount { get; set; }
        public int? pendingTickets { get; set; }
        public string? ticketCode { get; set; }
        public List<GroupList> Groups { get; set; }
    }

    public class GroupList 
    {
        public int id { get; set; }
        public string name { get; set; }

    }
}
