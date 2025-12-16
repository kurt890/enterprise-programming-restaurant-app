using KurtBorgEnterpriseHome.Factories;
using KurtBorgEnterpriseHome.Models;
using KurtBorgEnterpriseHome.Repositories;
using Microsoft.AspNetCore.Mvc;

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

                // Show preview
                return View("Preview", items);
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", $"Error processing file: {ex.Message}");
                return View("Index");
            }
        }

        [HttpPost]
        public async Task<IActionResult> Commit(
            [FromKeyedServices("InMemory")] IItemsRepository inMemoryRepository,
            [FromKeyedServices("Database")] IItemsRepository dbRepository)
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
    }
}

