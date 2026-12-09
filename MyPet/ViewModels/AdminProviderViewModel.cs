using System.ComponentModel.DataAnnotations;

namespace MyPet.ViewModels
{
    // The admin's provider form: Add (all the fields) and Edit (the basics only: the controller removes
    // Email and Password from ModelState, because they can't be changed there).
    // Price, description, hours... are the provider's own: they set them on their dashboard.
    public class AdminProviderViewModel
    {
        [Required(ErrorMessage = "Choose the type.")]
        [Display(Name = "Type")]
        public string ProviderType { get; set; } = "";      // Clinic, DayCare, Trainer, Walker, Shelter

        [Required(ErrorMessage = "Enter the name.")]
        [StringLength(100)]
        [Display(Name = "Name")]
        public string BusinessName { get; set; } = "";

        [Required(ErrorMessage = "Choose the area.")]
        [Display(Name = "Area")]
        public int? AreaId { get; set; }

        [Required(ErrorMessage = "Enter the phone number.")]
        [RegularExpression(@"^0[0-9]{8,9}$", ErrorMessage = "Enter a Jordanian number, e.g. 0791234567 or 065001234.")]
        [Display(Name = "Phone number")]
        public string Phone { get; set; } = "";

        // Add only: the login
        [Required(ErrorMessage = "Enter the login email.")]
        [EmailAddress]
        [Display(Name = "Login email")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Enter a first password.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "At least 8 characters.")]
        [RegularExpression(@".*[0-9].*", ErrorMessage = "Add at least one number.")]
        [DataType(DataType.Password)]
        [Display(Name = "First password")]
        public string? Password { get; set; }
    }
}
