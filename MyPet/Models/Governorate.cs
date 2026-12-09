using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Governorate
{
    public int GovernorateId { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Area> Areas { get; set; } = new List<Area>();

    public virtual ICollection<Order> Orders { get; set; } = new List<Order>();

    public virtual ICollection<UserProfile> UserProfiles { get; set; } = new List<UserProfile>();
}
