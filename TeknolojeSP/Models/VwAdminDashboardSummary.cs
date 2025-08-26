using System;
using System.Collections.Generic;

namespace TeknolojeSP.Models;

public partial class VwAdminDashboardSummary
{
    public int GroupId { get; set; }

    public string GroupName { get; set; } = null!;

    public string PeriodName { get; set; } = null!;

    public int? TotalTickets { get; set; }

    public string AvgCompletionTimeHhmmss { get; set; } = null!;

    public string LongestTicketTimeHhmmss { get; set; } = null!;

    public int LongestTimeTicketId { get; set; }

    public int? ReopenedCount { get; set; }

    public int? PendingTickets { get; set; }
}
