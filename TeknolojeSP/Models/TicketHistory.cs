using System;
using System.Collections.Generic;

namespace TeknolojeSP.Models;

public partial class TicketHistory
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public int FromUserId { get; set; }

    public int ToUserId { get; set; }

    public string CurentlyAt { get; set; } = null!;

    public string CurrentlyAtRole { get; set; } = null!;

    public bool IsActive { get; set; }

    public DateTimeOffset ChangedDate { get; set; }

    public string Action { get; set; } = null!;

    public string ActionDetail { get; set; } = null!;

    public virtual Ticket Ticket { get; set; } = null!;
}
