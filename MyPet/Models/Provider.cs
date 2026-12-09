using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class Provider
{
    public int ProviderId { get; set; }

    public string UserId { get; set; } = null!;

    public string ProviderType { get; set; } = null!;

    public string BusinessName { get; set; } = null!;

    public int AreaId { get; set; }

    public string Phone { get; set; } = null!;

    public string? About { get; set; }

    public decimal? Price { get; set; }

    public string? Specialty { get; set; }

    public byte? YearsExperience { get; set; }

    public byte SlotMinutes { get; set; }

    public byte MinNoticeHours { get; set; }

    public decimal AvgRating { get; set; }

    public int ReviewCount { get; set; }

    public int? ImageId { get; set; }

    public virtual ICollection<Aireport> Aireports { get; set; } = new List<Aireport>();

    public virtual Area Area { get; set; } = null!;

    public virtual ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    public virtual Image? Image { get; set; }

    public virtual ICollection<ProviderDaysOff> ProviderDaysOffs { get; set; } = new List<ProviderDaysOff>();

    public virtual ICollection<ProviderHour> ProviderHours { get; set; } = new List<ProviderHour>();

    public virtual ICollection<Review> Reviews { get; set; } = new List<Review>();

    public virtual ICollection<ShelterPet> ShelterPets { get; set; } = new List<ShelterPet>();
}
