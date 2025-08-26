using System;
using System.Collections.Generic;

namespace TeknolojeSP.Models;

public partial class User
{
    public int Id { get; set; }

    public string FirstName { get; set; } = null!;

    public string LastName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public string? Phone { get; set; }

    public int? OrganizationId { get; set; }

    public int RoleId { get; set; }

    public bool Status { get; set; }

    public string PasswordHash { get; set; } = null!;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? DeletedAt { get; set; }

    public string? ResetToken { get; set; }

    public DateTimeOffset? ResetTokenExpiresAt { get; set; }

    public virtual ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();

    public virtual ICollection<Client> Clients { get; set; } = new List<Client>();

    public virtual ICollection<Comment> Comments { get; set; } = new List<Comment>();

    public virtual Organization? Organization { get; set; }

    public virtual ICollection<ResourceOwner> ResourceOwners { get; set; } = new List<ResourceOwner>();

    public virtual ICollection<Resource> Resources { get; set; } = new List<Resource>();

    public virtual Role Role { get; set; } = null!;

    public virtual ICollection<Session> Sessions { get; set; } = new List<Session>();

    public virtual ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}
