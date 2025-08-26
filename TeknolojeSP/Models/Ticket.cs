using System;
using System.Collections.Generic;

namespace TeknolojeSP.Models;

public partial class Ticket
{
    public int Id { get; set; }

    public string TicketCode { get; set; } = null!;

    public int TicketSubmittedBy { get; set; }

    public int ProjectId { get; set; }

    public string Status { get; set; } = null!;

    public string Priority { get; set; } = null!;

    public string Description { get; set; } = null!;

    public int? WorkingHours { get; set; }

    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();

    public virtual Project Project { get; set; } = null!;

    public virtual ICollection<TicketAttachment> TicketAttachments { get; set; } = new List<TicketAttachment>();

    public virtual ICollection<TicketHistory> TicketHistories { get; set; } = new List<TicketHistory>();

    public virtual User TicketSubmittedByNavigation { get; set; } = null!;
}
