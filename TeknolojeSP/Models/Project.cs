using System;
using System.Collections.Generic;

namespace TeknolojeSP.Models;

public partial class Project
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Group> Groups { get; set; } = new List<Group>();

    public virtual ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}
