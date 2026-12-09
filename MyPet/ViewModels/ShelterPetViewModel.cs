using System.ComponentModel.DataAnnotations;

namespace MyPet.ViewModels
{
    // A shelter's pet (Create and Edit). Not in the form: ShelterID (the signed-in shelter), Status (the adoption
    // requests change it: Available -> Pending -> Adopted) and AddedAt.
    public class ShelterPetViewModel
    {
        public int ShelterPetId { get; set; }          // 0 for a new pet

        [Required(ErrorMessage = "Enter the pet's name.")]
        [StringLength(50)]
        [Display(Name = "Pet name")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Choose the type.")]
        [Display(Name = "Type")]
        public string PetType { get; set; } = "";       // Dog or Cat (CK_ShelterPets_Type)

        [StringLength(50)]
        [Display(Name = "Breed (optional)")]
        public string? Breed { get; set; }

        [Required(ErrorMessage = "Choose the gender.")]
        [Display(Name = "Gender")]
        public string Gender { get; set; } = "";        // Male or Female

        [Required(ErrorMessage = "Enter the age in months.")]
        [Range(0, 300, ErrorMessage = "Enter 0 to 300 months.")]
        [Display(Name = "Age (months)")]
        public short? AgeMonths { get; set; }

        [StringLength(1000)]
        [Display(Name = "About this pet")]
        public string? About { get; set; }

        [Display(Name = "Size")]
        public string? Size { get; set; }               // Small, Medium, Large or empty

        [Range(0.2, 90, ErrorMessage = "Enter 0.2 to 90 kg.")]
        [Display(Name = "Weight (kg)")]
        public decimal? WeightKg { get; set; }

        [StringLength(60)]
        [Display(Name = "Coat & colour")]
        public string? Coat { get; set; }

        [RegularExpression(@"^[0-9]{15}$", ErrorMessage = "A microchip number has 15 digits.")]
        [Display(Name = "Microchip number (optional)")]
        public string? MicrochipNo { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Spayed / neutered on (optional)")]
        public DateTime? NeuteredOn { get; set; }

        [Range(1, 5)]
        [Display(Name = "Energy level (1 calm - 5 very active)")]
        public byte? EnergyLevel { get; set; }

        [Required]
        [Display(Name = "Good with children")]
        public string GoodWithKids { get; set; } = "Not tested";

        [Required]
        [Display(Name = "Good with dogs")]
        public string GoodWithDogs { get; set; } = "Not tested";

        [Required]
        [Display(Name = "Good with cats")]
        public string GoodWithCats { get; set; } = "Not tested";

        [StringLength(500)]
        [Display(Name = "Health notes (optional)")]
        public string? HealthNotes { get; set; }

        // the photo, stored IN the database (the Images table): a new file replaces the old one
        [Display(Name = "The pet's photo")]
        public IFormFile? Photo { get; set; }

        [Display(Name = "Remove the photo")]
        public bool RemovePhoto { get; set; }
    }
}
