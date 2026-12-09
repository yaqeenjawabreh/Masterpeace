using System.ComponentModel.DataAnnotations;

namespace MyPet.ViewModels
{
    // What a provider changes on their profile. The basics (name, area, phone, login e-mail, type, status)
    // belong to the mypet admin, so they are NOT in this form: nobody can change them by adding a field.
    public class ProviderProfileViewModel
    {
        // Clinic: fee | Day care: per hour | Trainer: per session | Walker: per 30 minutes | Shelter: none (adoption is free)
        [Range(1, 500, ErrorMessage = "Enter a price from 1 to 500 JD.")]
        [Display(Name = "Price (JD)")]
        public decimal? Price { get; set; }

        [StringLength(1000)]
        [Display(Name = "Description")]
        public string? About { get; set; }

        // trainers only
        [StringLength(50)]
        [Display(Name = "Specialty")]
        public string? Specialty { get; set; }

        [Range(0, 60, ErrorMessage = "Enter 0 to 60 years.")]
        [Display(Name = "Years of experience")]
        public byte? YearsExperience { get; set; }

        // the photo, stored IN the database (the Images table): a new file replaces the old one
        [Display(Name = "Profile photo")]
        public IFormFile? Photo { get; set; }

        [Display(Name = "Remove the photo")]
        public bool RemovePhoto { get; set; }
    }
}
