using System.ComponentModel.DataAnnotations;

namespace MyPet.ViewModels
{
    // "My account": what the customer can change about themselves.
    // The e-mail is only shown (it is the login), so it is not in this form.
    public class ProfileViewModel
    {
        [Required(ErrorMessage = "Enter your full name.")]
        [StringLength(100, MinimumLength = 3, ErrorMessage = "The name must have 3 to 100 characters.")]
        [Display(Name = "Full name")]
        public string FullName { get; set; } = "";

        [Required(ErrorMessage = "Enter your phone number.")]
        [RegularExpression(@"^07[789][0-9]{7}$", ErrorMessage = "Enter a Jordanian mobile number, e.g. 0791234567.")]
        [Display(Name = "Phone number")]
        public string Phone { get; set; } = "";

        [Display(Name = "City")]
        public int? GovernorateId { get; set; }
    }
}
