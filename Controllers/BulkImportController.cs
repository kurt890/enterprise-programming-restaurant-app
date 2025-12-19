using KurtBorgEnterpriseHome.Factories;
using KurtBorgEnterpriseHome.Models;
using KurtBorgEnterpriseHome.Repositories;
using Microsoft.AspNetCore.Mvc;
using System.IO.Compression;

namespace KurtBorgEnterpriseHome.Controllers
{
    public class BulkImportController : Controller
    {
        private readonly IConfiguration _configuration;

        public BulkImportController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> BulkImport(
            IFormFile jsonFile,
            [FromKeyedServices("InMemory")] IItemsRepository repository)
        {
            if (jsonFile == null || jsonFile.Length == 0)
            {
                ModelState.AddModelError("", "Please upload a valid JSON file.");
                return View("Index");
            }

            try
            {
                string jsonContent;
                using (var reader = new StreamReader(jsonFile.OpenReadStream()))
                {
                    jsonContent = await reader.ReadToEndAsync();
                }

                // Use Factory to create items
                var items = ImportItemFactory.Create(jsonContent);

                if (items.Count == 0)
                {
                    ModelState.AddModelError("", "No valid items found in the JSON file.");
                    return View("Index");
                }

                // Save to in-memory repository
                await repository.SaveAsync(items);

                // Generate ZIP file with folders for images
                var zipBytes = GenerateImageZip(items);
                
                // Store ZIP in TempData for download
                TempData["ImageZip"] = Convert.ToBase64String(zipBytes);
                TempData["ItemCount"] = items.Count;

                // Show preview
                return View("Preview", items);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error processing file: {ex.Message}");
                return View("Index");
            }
        }

        [HttpGet]
        public IActionResult DownloadImageTemplate()
        {
            var zipBase64 = TempData["ImageZip"] as string;
            if (string.IsNullOrEmpty(zipBase64))
            {
                return NotFound("No image template available. Please upload JSON first.");
            }

            // Keep it in TempData for next request
            TempData.Keep("ImageZip");
            TempData.Keep("ItemCount");

            var zipBytes = Convert.FromBase64String(zipBase64);
            return File(zipBytes, "application/zip", "image-template.zip");
        }

        private byte[] GenerateImageZip(List<IItemValidating> items)
        {
            using var memoryStream = new MemoryStream();
            using (var archive = new ZipArchive(memoryStream, ZipArchiveMode.Create, true))
            {
                // Create default placeholder image content (1x1 pixel PNG)
                byte[] defaultImageBytes = Convert.FromBase64String(
                    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

                foreach (var item in items)
                {
                    string itemId = "";
                    if (item is Restaurant restaurant)
                    {
                        itemId = $"restaurant-{restaurant.Id}";
                    }
                    else if (item is MenuItem menuItem)
                    {
                        itemId = $"menuitem-{menuItem.Id}";
                    }

                    // Create folder entry
                    var folderEntry = archive.CreateEntry($"{itemId}/");
                    
                    // Create default.jpg in the folder
                    var imageEntry = archive.CreateEntry($"{itemId}/default.jpg");
                    using var imageStream = imageEntry.Open();
                    imageStream.Write(defaultImageBytes, 0, defaultImageBytes.Length);
                }
            }

            return memoryStream.ToArray();
        }

        [HttpPost]
        public async Task<IActionResult> Commit(
            IFormFile zipFile,
            [FromKeyedServices("InMemory")] IItemsRepository inMemoryRepository,
            [FromKeyedServices("Database")] IItemsRepository dbRepository,
            [FromServices] IWebHostEnvironment environment)
        {
            try
            {
                // Get items from in-memory
                var items = await inMemoryRepository.GetAllAsync();

                if (items.Count == 0)
                {
                    TempData["Error"] = "No items to commit.";
                    return RedirectToAction("Index");
                }

                // Process uploaded ZIP file with images
                if (zipFile != null && zipFile.Length > 0)
                {
                    await ProcessImageZip(zipFile, items, environment);
                }

                // Save to database
                await dbRepository.SaveAsync(items);

                // Clear in-memory cache
                await inMemoryRepository.ClearAsync();

                TempData["Success"] = $"Successfully committed {items.Count} items to the database.";
                return RedirectToAction("Index", "Catalog");
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error committing items: {ex.Message}";
                return RedirectToAction("Index");
            }
        }

        private async Task ProcessImageZip(IFormFile zipFile, List<IItemValidating> items, IWebHostEnvironment environment)
        {
            var uploadsPath = Path.Combine(environment.WebRootPath, "uploads", "items");
            Directory.CreateDirectory(uploadsPath);

            using var zipStream = zipFile.OpenReadStream();
            using var archive = new ZipArchive(zipStream, ZipArchiveMode.Read);

            foreach (var entry in archive.Entries)
            {
                // Skip directory entries
                if (string.IsNullOrEmpty(entry.Name)) continue;

                // Get folder name (restaurant-X or menuitem-X)
                var folderName = Path.GetDirectoryName(entry.FullName)?.Replace("\\", "/");
                if (string.IsNullOrEmpty(folderName)) continue;

                // Parse item type and ID
                var parts = folderName.Split('-');
                if (parts.Length < 2) continue;

                var itemType = parts[0].ToLower();
                var itemIdStr = string.Join("-", parts.Skip(1));

                // Generate unique filename
                var extension = Path.GetExtension(entry.Name);
                var uniqueFileName = $"{folderName.Replace("/", "-")}-{Guid.NewGuid()}{extension}";
                var filePath = Path.Combine(uploadsPath, uniqueFileName);

                // Extract and save image
                using (var entryStream = entry.Open())
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await entryStream.CopyToAsync(fileStream);
                }

                // Update corresponding item's ImagePath
                var relativePath = $"/uploads/items/{uniqueFileName}";
                
                if (itemType == "restaurant" && int.TryParse(itemIdStr, out int restaurantId))
                {
                    var restaurant = items.OfType<Restaurant>().FirstOrDefault(r => r.Id == restaurantId);
                    if (restaurant != null)
                    {
                        restaurant.ImagePath = relativePath;
                    }
                }
                else if (itemType == "menuitem" && Guid.TryParse(itemIdStr, out Guid menuItemId))
                {
                    var menuItem = items.OfType<MenuItem>().FirstOrDefault(m => m.Id == menuItemId);
                    if (menuItem != null)
                    {
                        menuItem.ImagePath = relativePath;
                    }
                }
            }
        }
    }
}

