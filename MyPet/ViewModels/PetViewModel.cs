using System.ComponentModel.DataAnnotations;

namespace MyPet.ViewModels
{
    // The Add / Edit pet form. A ViewModel and not the Pet table, so the form can never set OwnerId:
    // the owner is always the signed-in user (set in the controller).
    public class PetViewModel
    {
        public int PetId { get; set; }          // 0 when adding, the pet's id when editing (a hidden field)

        [Required(ErrorMessage = "Enter your pet's name.")]
        [StringLength(50)]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Choose the type.")]
        [Display(Name = "Type")]
        public string PetType { get; set; } = "";     // Dog, Cat, Bird, Fish, Other (CHECK in the database)

        [Range(0, 40, ErrorMessage = "The age must be from 0 to 40 years.")]
        [Display(Name = "Age (years)")]
        public decimal? AgeYears { get; set; }

        // the photo, stored IN the database (the Images table): a new file replaces the old one
        [Display(Name = "Your pet's photo")]
        public IFormFile? Photo { get; set; }

        [Display(Name = "Remove the photo")]
        public bool RemovePhoto { get; set; }
    }
}
