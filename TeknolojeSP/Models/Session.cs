using System;
using System.Collections.Generic;

namespace TeknolojeSP.Models;

public partial class Session
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public string? AccessTokenJti { get; set; }

    public string? UserAgent { get; set; }

    public string? IpAddress { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public bool? IsRevoked { get; set; }

    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    public virtual User User { get; set; } = null!;
}
