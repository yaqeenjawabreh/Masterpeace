using System.ComponentModel.DataAnnotations;

namespace MyPet.ViewModels
{
    // The admin's article form (Create and Edit). The Slug (the short name in the URL) is made from the title
    // by the controller, and PublishedAt is set when the article is published.
    public class ArticleViewModel
    {
        [Required(ErrorMessage = "Enter the title.")]
        [StringLength(150)]
        [Display(Name = "Article title")]
        public string Title { get; set; } = "";

        [Required(ErrorMessage = "Choose the category.")]
        [Display(Name = "Category")]
        public string Category { get; set; } = "";

        [Required(ErrorMessage = "Enter the author.")]
        [StringLength(100)]
        [Display(Name = "Author")]
        public string AuthorName { get; set; } = "mypet Team";

        [StringLength(300)]
        [Display(Name = "Short summary")]
        public string? Summary { get; set; }

        [Required(ErrorMessage = "Write the article.")]
        [Display(Name = "Content")]
        public string Content { get; set; } = "";

        // the photo, stored IN the database (the Images table): a new file replaces the old one
        [Display(Name = "Cover photo")]
        public IFormFile? Photo { get; set; }

        [Display(Name = "Remove the photo")]
        public bool RemovePhoto { get; set; }

        [Display(Name = "Status")]
        public string Status { get; set; } = "Draft";            // Draft or Published
    }
}
