using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class UserProfile
{
    public string UserId { get; set; } = null!;

    public string FullName { get; set; } = null!;

    public string Status { get; set; } = null!;

    public bool MustChangePassword { get; set; }

    public DateTime CreatedAt { get; set; }

    public int? GovernorateId { get; set; }

    public virtual Governorate? Governorate { get; set; }
}
