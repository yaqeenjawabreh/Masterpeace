using System.ComponentModel.DataAnnotations;

namespace MyPet.ViewModels
{
    // The assistant's page: the new question, and the chat so far.
    // The chat is not saved in the database: the page sends it back with every question (hidden fields
    // History[0].Role, History[0].Text, ...), so it is gone when the page is closed.
    public class AssistantViewModel
    {
        [Required(ErrorMessage = "Write your question.")]
        [StringLength(1000, ErrorMessage = "A question can be up to 1000 characters.")]
        public string? Question { get; set; }

        public List<ChatLine> History { get; set; } = new List<ChatLine>();
    }

    // one message of the chat
    public class ChatLine
    {
        public string Role { get; set; } = "user";      // "user" (the customer) or "assistant" (the AI)

        [StringLength(6000)]
        public string Text { get; set; } = "";
    }
}
