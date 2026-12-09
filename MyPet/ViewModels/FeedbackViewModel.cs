using System.ComponentModel.DataAnnotations;

namespace MyPet.ViewModels
{
    // The feedback form. Used twice:
    //   Feedback/Index     general feedback about the Shop or the Website (Topic is needed)
    //   Feedback/Rate/1003 rating a completed booking (the service and the provider come from the booking, so no Topic)
    public class FeedbackViewModel
    {
        // "Shop" or "Website" (checked in the controller, only for general feedback)
        [Display(Name = "What is your feedback about?")]
        public string? Topic { get; set; }

        [Required(ErrorMessage = "Please choose a rating.")]
        [Range(1, 5, ErrorMessage = "Please choose a rating.")]
        [Display(Name = "How was your experience?")]
        public int? Rating { get; set; }

        [Required(ErrorMessage = "Write at least 15 characters.")]
        [StringLength(300, MinimumLength = 15, ErrorMessage = "Write 15 to 300 characters.")]
        [Display(Name = "Your feedback")]
        public string? Message { get; set; }
    }
}
