using System.ComponentModel.DataAnnotations;

namespace MyPet.ViewModels
{
    // The admin's product form (Create and Edit). The options and the specifications are typed one per line,
    // like the front-end's form, and the controller turns each line into a row of ProductOptions / ProductSpecs.
    // Not in the form: AvgRating and ReviewCount (the trigger keeps them up to date) and CreatedAt.
    // The photo is a file the admin chooses (IFormFile): its bytes are saved in the Images table.
    public class ProductViewModel
    {
        [Required(ErrorMessage = "Enter the product name.")]
        [StringLength(100)]
        [Display(Name = "Product name")]
        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Choose the category.")]
        [Display(Name = "Category")]
        public int? CategoryId { get; set; }

        [Required(ErrorMessage = "Choose the pet type.")]
        [Display(Name = "Pet type")]
        public string PetType { get; set; } = "";              // Dogs, Cats, Birds, Fish

        [Required(ErrorMessage = "Enter the price.")]
        [Range(0.1, 10000, ErrorMessage = "Enter a price above 0.")]
        [Display(Name = "Price (JD)")]
        public decimal? Price { get; set; }

        [Required(ErrorMessage = "Enter the stock.")]
        [Range(0, 100000, ErrorMessage = "Enter 0 or more.")]
        [Display(Name = "Stock quantity")]
        public int? Stock { get; set; }

        [Display(Name = "Status")]
        public string Status { get; set; } = "Active";         // Inactive = hidden from the shop

        [StringLength(1000)]
        [Display(Name = "Description")]
        public string? Description { get; set; }

        [StringLength(50)]
        [Display(Name = "Brand (optional)")]
        public string? Brand { get; set; }

        [StringLength(20)]
        [RegularExpression(@"^[A-Z0-9-]+$", ErrorMessage = "Capital letters, numbers and - only, e.g. FD-CAT-001.")]
        [Display(Name = "SKU (optional)")]
        public string? Sku { get; set; }

        // the photo, stored IN the database (the Images table): a new file replaces the old one
        [Display(Name = "Product photo")]
        public IFormFile? Photo { get; set; }

        [Display(Name = "Remove the photo")]
        public bool RemovePhoto { get; set; }

        [StringLength(600)]
        [Display(Name = "Highlights (one per line)")]
        public string? Highlights { get; set; }

        // "Size: 4 kg = 22"  (a price = this option replaces the product price) or "Flavour: Chicken"
        [Display(Name = "Options (one per line)")]
        public string? OptionsText { get; set; }

        // "Made in: France"
        [Display(Name = "Specifications (one per line)")]
        public string? SpecsText { get; set; }
    }
}
