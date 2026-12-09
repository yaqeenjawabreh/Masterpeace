using MyPet.Data;
using MyPet.Models;

namespace MyPet.Helpers
{
    // The photos of the data are stored IN the database (the Images table), not as files in the project.
    // This class turns the photo a user chose in a form into a row of Images, and deletes a photo that is replaced.
    // It is "static": no object is made, the controllers call ImageHelper.Check(...) directly.
    //
    // 🆕 IFormFile: the file a user chose with <input type="file" name="Photo">. The form must have
    //    enctype="multipart/form-data", otherwise the browser does not send the file.
    public static class ImageHelper
    {
        public const int MaxBytes = 2 * 1024 * 1024;                                  // 2 MB, like CK_Images_Size
        private static readonly string[] _types = { "image/jpeg", "image/png", "image/webp" };   // like CK_Images_Type

        // The problem with the photo, or null when it is fine.
        public static string? Check(IFormFile photo)
        {
            if (photo.Length == 0)
            {
                return "The photo is empty.";
            }
            if (photo.Length > MaxBytes)
            {
                return "The photo is larger than 2 MB. Choose a smaller one.";
            }
            if (!_types.Contains(photo.ContentType))
            {
                return "Choose a JPG, PNG or WEBP photo.";
            }
            return null;
        }

        // The photo -> a new Image row (not saved yet: SaveChangesAsync saves it with the row that points to it).
        public static async Task<Image> ToImageAsync(IFormFile photo)
        {
            // read the bytes of the file into memory, then into a byte[] (the VARBINARY(MAX) column)
            var memory = new MemoryStream();
            await photo.CopyToAsync(memory);

            string fileName = Path.GetFileName(photo.FileName);      // only the name, never a folder path
            if (fileName.Length > 200)
            {
                fileName = fileName.Substring(fileName.Length - 200);  // FileName is NVARCHAR(200)
            }

            return new Image
            {
                FileName = fileName,
                ContentType = photo.ContentType,
                Data = memory.ToArray(),
                CreatedAt = DateTime.Now
            };
        }

        // Deletes a photo nobody uses any more (after a row got a new photo, or its photo was removed).
        public static async Task DeleteAsync(ApplicationDbContext context, int? imageId)
        {
            if (imageId == null)
            {
                return;
            }
            var image = await context.Images.FindAsync(imageId);
            if (image != null)
            {
                context.Images.Remove(image);
                await context.SaveChangesAsync();
            }
        }
    }
}
