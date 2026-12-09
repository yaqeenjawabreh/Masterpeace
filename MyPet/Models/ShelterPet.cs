using System;
using System.Collections.Generic;

namespace MyPet.Models;

public partial class ShelterPet
{
    public int ShelterPetId { get; set; }

    public int ShelterId { get; set; }

    public string Name { get; set; } = null!;

    public string PetType { get; set; } = null!;

    public string? Breed { get; set; }

    public string Gender { get; set; } = null!;

    public short AgeMonths { get; set; }

    public string? About { get; set; }

    public string? Size { get; set; }

    public decimal? WeightKg { get; set; }

    public string? Coat { get; set; }

    public string? MicrochipNo { get; set; }

    public DateOnly? NeuteredOn { get; set; }

    public byte? EnergyLevel { get; set; }

    public string GoodWithKids { get; set; } = null!;

    public string GoodWithDogs { get; set; } = null!;

    public string GoodWithCats { get; set; } = null!;

    public string? HealthNotes { get; set; }

    public string Status { get; set; } = null!;

    public DateTime AddedAt { get; set; }

    public int? ImageId { get; set; }

    public virtual ICollection<AdoptionRequest> AdoptionRequests { get; set; } = new List<AdoptionRequest>();

    public virtual Image? Image { get; set; }

    public virtual Provider Shelter { get; set; } = null!;

    public virtual ICollection<ShelterPetVaccination> ShelterPetVaccinations { get; set; } = new List<ShelterPetVaccination>();
}
