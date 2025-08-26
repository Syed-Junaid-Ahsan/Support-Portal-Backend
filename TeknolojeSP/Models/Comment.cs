using System;
using System.Collections.Generic;

namespace TeknolojeSP.Models;

public partial class Comment
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public int UserId { get; set; }

    public string? Message { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public virtual ICollection<CommentAttachment> CommentAttachments { get; set; } = new List<CommentAttachment>();

    public virtual Ticket Ticket { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}
