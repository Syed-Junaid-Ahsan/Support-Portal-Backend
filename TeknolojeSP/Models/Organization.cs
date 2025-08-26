using System;
using System.Collections.Generic;

namespace TeknolojeSP.Models;

public partial class Organization
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Location { get; set; }

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}
