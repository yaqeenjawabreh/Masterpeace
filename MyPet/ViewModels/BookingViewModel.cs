using System.ComponentModel.DataAnnotations;

namespace MyPet.ViewModels
{
    // The "Book" form of the 4 services (Clinic, Day Care, Training, Walking).
    // The provider comes from the URL (/Services/Book/1), never from the form.
    // Each service uses only some of the fields: the controller checks the ones it needs.
    // The card number and the CVV are only checked, never saved: the booking keeps the last 4 digits of the card.
    public class BookingViewModel
    {
        [Required(ErrorMessage = "Please choose a pet.")]
        [Display(Name = "Choose your pet")]
        public int? PetId { get; set; }

        [Required(ErrorMessage = "Choose a date.")]
        [DataType(DataType.Date)]
        [Display(Name = "Date")]
        public DateTime? BookingDate { get; set; }

        [Required(ErrorMessage = "Please choose a time.")]
        [Display(Name = "Time")]
        public TimeOnly? StartTime { get; set; }          // the radio buttons send "09:30"

        // Clinic: the reason for the visit
        [StringLength(50)]
        [Display(Name = "Reason for visit")]
        public string? Reason { get; set; }

        // Day care: 1 - 10 hours
        [Display(Name = "How many hours?")]
        public byte? Hours { get; set; }

        // Training: "Private session" or "Group session"
        [StringLength(30)]
        [Display(Name = "Session type")]
        public string? SessionType { get; set; }

        // Walking: 30 or 60 minutes, and where the walker picks the dog up
        [Display(Name = "Duration")]
        public short? DurationMinutes { get; set; }

        [StringLength(200)]
        [Display(Name = "Pickup address")]
        public string? PickupAddress { get; set; }

        [StringLength(500)]
        [Display(Name = "Notes (optional)")]
        public string? Notes { get; set; }

        // the payment (bookings are always paid online by card)
        [Required(ErrorMessage = "Enter the card number.")]
        [Display(Name = "Card number")]
        public string? CardNumber { get; set; }

        [Required(ErrorMessage = "Enter the expiry date.")]
        [Display(Name = "Expiry (MM/YY)")]
        public string? Expiry { get; set; }

        [Required(ErrorMessage = "Enter the CVV.")]
        [Display(Name = "CVV")]
        public string? Cvv { get; set; }
    }
}
