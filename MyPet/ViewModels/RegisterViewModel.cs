using System.ComponentModel.DataAnnotations;

namespace MyPet.ViewModels
{
    // The fields of the Sign up form. A ViewModel, not the table: the form must never set the role or the user id.
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Enter your full name.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "The name must have 3 to 100 characters.")]
        [Display(Name = "Full Name")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Enter your email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        public string Email { get; set; } = "";

        [Required(ErrorMessage = "Enter your phone number.")]
        [RegularExpression(@"^07[789][0-9]{7}$", ErrorMessage = "Enter a Jordanian mobile number, e.g. 0791234567.")]
        [Display(Name = "Phone Number")]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Choose a password.")]
        [StringLength(100, MinimumLength = 8, ErrorMessage = "Use at least 8 characters.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = "";

        [Required(ErrorMessage = "Type the password again.")]
        [Compare("Password", ErrorMessage = "The passwords do not match.")]
        [DataType(DataType.Password)]
        [Display(Name = "Confirm Password")]
        public string ConfirmPassword { get; set; } = "";

        // checked in AccountController.Register: [Range] on a bool breaks the browser's validation
        // (it compares "true" as a number, so the form never sends even when the box is ticked)
        public bool AgreeTerms { get; set; }
    }
}
