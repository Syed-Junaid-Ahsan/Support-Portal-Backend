using System;
using System.Collections.Generic;

namespace TeknolojeSP.Models;

public partial class TicketAttachment
{
    public int Id { get; set; }

    public int TicketId { get; set; }

    public string FileName { get; set; } = null!;

    public string FilePath { get; set; } = null!;

    public string? ContentType { get; set; }

    public DateTimeOffset UploadDate { get; set; }

    public long? FileSize { get; set; }

    public int UploadedBy { get; set; }

    public virtual Ticket Ticket { get; set; } = null!;
}
