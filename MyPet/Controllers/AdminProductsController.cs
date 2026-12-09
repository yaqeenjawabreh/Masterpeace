using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using MyPet.Helpers;
using MyPet.Data;
using MyPet.Models;
using MyPet.ViewModels;

namespace MyPet.Controllers
{
    // The shop's products: list, add, edit, and show / hide (Active / Inactive).
    // There is no Delete: old orders, carts and reviews point to the product, so it stays and is made Inactive
    // (the shop shows Active products only).
    [Authorize(Roles = "Admin")]
    public class AdminProductsController : Controller
    {
        private readonly ApplicationDbContext _context;

        private readonly string[] _petTypes = { "Dogs", "Cats", "Birds", "Fish" };     // CK_Products_PetType

        public AdminProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: /AdminProducts?status=Active&q=cat
        public async Task<IActionResult> Index(string? status, string? q)
        {
            IQueryable<Product> query = _context.Products.Include(p => p.Category);
            if (status == "Active" || status == "Inactive")
            {
                query = query.Where(p => p.Status == status);
            }
            if (!string.IsNullOrWhiteSpace(q))
            {
                query = query.Where(p => p.Name.Contains(q) || p.Sku!.Contains(q) || p.Brand!.Contains(q));
            }
            ViewBag.Status = status;
            ViewBag.Q = q;
            ViewBag.OutOfStock = await _context.Products.CountAsync(p => p.Status == "Active" && p.Stock == 0);
            return View(await query.OrderBy(p => p.Name).ToListAsync());
        }

        // GET: /AdminProducts/Create
        public async Task<IActionResult> Create()
        {
            await LoadListsAsync();
            return View(new ProductViewModel());
        }

        // POST: /AdminProducts/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(ProductViewModel model)
        {
            var options = ReadOptions(model.OptionsText);
            var specs = ReadSpecs(model.SpecsText);

            // the photo: a JPG, PNG or WEBP of 2 MB at most (stored in the database)
            if (model.Photo != null)
            {
                string? photoProblem = ImageHelper.Check(model.Photo);
                if (photoProblem != null)
                {
                    ModelState.AddModelError("Photo", photoProblem);
                }
            }
            await CheckModelAsync(model, 0);
            if (!ModelState.IsValid)
            {
                await LoadListsAsync();
                return View(model);
            }

            var product = new Product { CreatedAt = DateTime.Now };
            CopyToProduct(model, product);
            if (model.Photo != null)
            {
                product.Image = await ImageHelper.ToImageAsync(model.Photo);     // a new row of Images, saved with the product
            }
            product.ProductOptions = options;          // EF saves the product, then its options and specs
            product.ProductSpecs = specs;
            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            TempData["Msg"] = product.Name + " is added" + (product.Status == "Active" ? " and on the shop now." : " (Inactive: hidden from the shop).");
            return RedirectToAction(nameof(Index));
        }

        // GET: /AdminProducts/Edit/3
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products
                .Include(p => p.ProductOptions)
                .Include(p => p.ProductSpecs)
                .FirstOrDefaultAsync(p => p.ProductId == id);
            if (product == null)
            {
                return NotFound();
            }

            // the rows back to text, one per line, in their order
            string optionsText = "";
            foreach (var o in product.ProductOptions.OrderBy(o => o.OptionId))         // the order they were typed in
            {
                optionsText = optionsText + o.OptionName + ": " + o.Value + (o.Price != null ? " = " + o.Price.Value.ToString("0.##") : "") + "\n";
            }
            string specsText = "";
            foreach (var s in product.ProductSpecs.OrderBy(s => s.SpecId))
            {
                specsText = specsText + s.Label + ": " + s.Value + "\n";
            }

            var model = new ProductViewModel
            {
                Name = product.Name,
                CategoryId = product.CategoryId,
                PetType = product.PetType,
                Price = product.Price,
                Stock = product.Stock,
                Status = product.Status,
                Description = product.Description,
                Brand = product.Brand,
                Sku = product.Sku,
                Highlights = product.Highlights,
                OptionsText = optionsText,
                SpecsText = specsText
            };
            ViewBag.ImageId = product.ImageId;        // the current photo (shown above the file box)
            ViewBag.ProductId = id;
            ViewBag.Rating = product.AvgRating.ToString("0.0") + " (" + product.ReviewCount + " reviews)";
            await LoadListsAsync();
            return View(model);
        }

        // POST: /AdminProducts/Edit/3
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, ProductViewModel model)
        {
            var product = await _context.Products
                .Include(p => p.ProductOptions)
                .Include(p => p.ProductSpecs)
                .FirstOrDefaultAsync(p => p.ProductId == id);
            if (product == null)
            {
                return NotFound();
            }

            var options = ReadOptions(model.OptionsText);
            var specs = ReadSpecs(model.SpecsText);

            // the photo: a JPG, PNG or WEBP of 2 MB at most (stored in the database)
            if (model.Photo != null)
            {
                string? photoProblem = ImageHelper.Check(model.Photo);
                if (photoProblem != null)
                {
                    ModelState.AddModelError("Photo", photoProblem);
                }
            }
            await CheckModelAsync(model, id);
            if (!ModelState.IsValid)
            {
                ViewBag.ProductId = id;
                ViewBag.Rating = product.AvgRating.ToString("0.0") + " (" + product.ReviewCount + " reviews)";
                ViewBag.ImageId = product.ImageId;
                await LoadListsAsync();
                return View(model);
            }

            CopyToProduct(model, product);

            // the photo: a new file replaces the old one, "Remove the photo" takes it away
            int? oldImageId = product.ImageId;
            if (model.Photo != null)
            {
                product.Image = await ImageHelper.ToImageAsync(model.Photo);
            }
            else if (model.RemovePhoto)
            {
                product.ImageId = null;
            }

            // the old options and specs are replaced by the new lines (carts and orders keep the option as text)
            _context.ProductOptions.RemoveRange(product.ProductOptions);
            _context.ProductSpecs.RemoveRange(product.ProductSpecs);
            foreach (var o in options)
            {
                product.ProductOptions.Add(o);
            }
            foreach (var s in specs)
            {
                product.ProductSpecs.Add(s);
            }
            await _context.SaveChangesAsync();
            if (oldImageId != product.ImageId)
            {
                await ImageHelper.DeleteAsync(_context, oldImageId);              // the old photo is not used any more
            }

            TempData["Msg"] = product.Name + " is saved.";
            return RedirectToAction(nameof(Index));
        }

        // POST: /AdminProducts/ToggleStatus/3   (show on the shop / hide from the shop)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound();
            }
            product.Status = product.Status == "Active" ? "Inactive" : "Active";
            await _context.SaveChangesAsync();
            TempData["Msg"] = product.Name + (product.Status == "Active" ? " is on the shop again." : " is hidden from the shop.");
            return RedirectToAction(nameof(Index));
        }

        // ---------------------------------------------------------------------------------------------

        // "Size: 4 kg = 22" -> OptionName "Size", Value "4 kg", Price 22. A wrong line adds an error to ModelState.
        private List<ProductOption> ReadOptions(string? text)
        {
            var list = new List<ProductOption>();
            if (string.IsNullOrWhiteSpace(text))
            {
                return list;
            }
            foreach (var raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line == "")
                {
                    continue;
                }

                int colon = line.IndexOf(':');
                if (colon <= 0)
                {
                    ModelState.AddModelError("OptionsText", "\"" + line + "\": write it as Name: Value, e.g. Size: 4 kg = 22");
                    continue;
                }
                string name = line.Substring(0, colon).Trim();
                string value = line.Substring(colon + 1).Trim();

                // " = 22" at the end: this option has its own price
                decimal? price = null;
                int equals = value.IndexOf('=');
                if (equals >= 0)
                {
                    if (!decimal.TryParse(value.Substring(equals + 1).Trim(), out decimal p) || p <= 0)
                    {
                        ModelState.AddModelError("OptionsText", "\"" + line + "\": the price after = must be a number above 0.");
                        continue;
                    }
                    price = p;
                    value = value.Substring(0, equals).Trim();
                }

                if (name == "" || value == "" || name.Length > 30 || value.Length > 50)
                {
                    ModelState.AddModelError("OptionsText", "\"" + line + "\": the name (up to 30) and the value (up to 50) are needed.");
                    continue;
                }
                if (list.Any(o => o.OptionName == name && o.Value == value))
                {
                    ModelState.AddModelError("OptionsText", "\"" + line + "\" is written twice.");      // UQ_ProductOptions_Value
                    continue;
                }
                list.Add(new ProductOption { OptionName = name, Value = value, Price = price, SortOrder = (byte)list.Count });
            }
            return list;
        }

        // "Made in: France" -> Label "Made in", Value "France"
        private List<ProductSpec> ReadSpecs(string? text)
        {
            var list = new List<ProductSpec>();
            if (string.IsNullOrWhiteSpace(text))
            {
                return list;
            }
            foreach (var raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line == "")
                {
                    continue;
                }
                int colon = line.IndexOf(':');
                string label = colon > 0 ? line.Substring(0, colon).Trim() : "";
                string value = colon > 0 ? line.Substring(colon + 1).Trim() : "";
                if (label == "" || value == "" || label.Length > 40 || value.Length > 200)
                {
                    ModelState.AddModelError("SpecsText", "\"" + line + "\": write it as Label: Value, e.g. Made in: France");
                    continue;
                }
                if (list.Any(s => s.Label == label))
                {
                    ModelState.AddModelError("SpecsText", "\"" + label + "\" is written twice.");      // UQ_ProductSpecs_Label
                    continue;
                }
                list.Add(new ProductSpec { Label = label, Value = value, SortOrder = (byte)list.Count });
            }
            return list;
        }

        // the checks Data Annotations can't do
        private async Task CheckModelAsync(ProductViewModel model, int productId)
        {
            if (!_petTypes.Contains(model.PetType)) { ModelState.AddModelError("PetType", "Choose the pet type."); }
            if (model.Status != "Active" && model.Status != "Inactive") { ModelState.AddModelError("Status", "Choose the status."); }
            if (model.CategoryId != null && !await _context.Categories.AnyAsync(c => c.CategoryId == model.CategoryId))
            {
                ModelState.AddModelError("CategoryId", "Choose the category.");
            }
            // the name and the SKU belong to one product only (UNIQUE)
            if (await _context.Products.AnyAsync(p => p.Name == model.Name && p.ProductId != productId))
            {
                ModelState.AddModelError("Name", "Another product already has this name.");
            }
            if (!string.IsNullOrEmpty(model.Sku) && await _context.Products.AnyAsync(p => p.Sku == model.Sku && p.ProductId != productId))
            {
                ModelState.AddModelError("Sku", "Another product already has this SKU.");
            }
        }

        // the form -> the table row
        private void CopyToProduct(ProductViewModel model, Product product)
        {
            product.Name = model.Name.Trim();
            product.CategoryId = model.CategoryId!.Value;
            product.PetType = model.PetType;
            product.Price = model.Price!.Value;
            product.Stock = model.Stock!.Value;
            product.Status = model.Status;
            product.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
            product.Brand = string.IsNullOrWhiteSpace(model.Brand) ? null : model.Brand.Trim();
            product.Sku = string.IsNullOrWhiteSpace(model.Sku) ? null : model.Sku.Trim();
            product.Highlights = string.IsNullOrWhiteSpace(model.Highlights) ? null : model.Highlights.Trim();
        }

        // the dropdowns
        private async Task LoadListsAsync()
        {
            ViewBag.Categories = await _context.Categories
                .OrderBy(c => c.Name)
                .Select(c => new SelectListItem { Value = c.CategoryId.ToString(), Text = c.Name })
                .ToListAsync();
            ViewBag.PetTypes = _petTypes;
        }
    }
}
