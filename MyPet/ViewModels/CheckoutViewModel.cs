using System.ComponentModel.DataAnnotations;

namespace MyPet.ViewModels
{
    // The Checkout form: the delivery address and the payment.
    // The card number and the CVV are only checked, never saved: the order keeps the last 4 digits of the card.
    public class CheckoutViewModel
    {
        [Required(ErrorMessage = "Enter the full name.")]
        [StringLength(100)]
        [Display(Name = "Full Name")]
        public string CustomerName { get; set; } = "";

        [Required(ErrorMessage = "Enter the phone number.")]
        [RegularExpression(@"^07[789][0-9]{7}$", ErrorMessage = "Enter a Jordanian mobile number, e.g. 0791234567.")]
        [Display(Name = "Phone Number")]
        public string Phone { get; set; } = "";

        [Required(ErrorMessage = "Enter your address.")]
        [StringLength(200)]
        [Display(Name = "Street Address")]
        public string Address { get; set; } = "";

        [Required(ErrorMessage = "Choose a city.")]
        [Display(Name = "City")]
        public int? GovernorateId { get; set; }

        [StringLength(10)]
        [Display(Name = "Postal Code")]
        public string? PostalCode { get; set; }

        [Required]
        [Display(Name = "Payment Method")]
        public string PaymentMethod { get; set; } = "Card";      // "Card" or "Cash"

        // only when PaymentMethod is "Card" (checked in the controller)
        [Display(Name = "Card Number")]
        public string? CardNumber { get; set; }

        [Display(Name = "Expiry (MM/YY)")]
        public string? Expiry { get; set; }

        [Display(Name = "CVV")]
        public string? Cvv { get; set; }

        [StringLength(20)]
        [Display(Name = "Promo Code")]
        public string? PromoCode { get; set; }
    }
}
