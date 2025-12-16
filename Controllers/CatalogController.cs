using KurtBorgEnterpriseHome.Models;
using KurtBorgEnterpriseHome.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace KurtBorgEnterpriseHome.Controllers
{
    public class CatalogController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IItemsRepository _repository;

        public CatalogController(
            ApplicationDbContext context,
            [FromKeyedServices("Database")] IItemsRepository repository)
        {
            _context = context;
            _repository = repository;
        }

        public async Task<IActionResult> Index(string view = "card", bool pending = false)
        {
            var items = new List<IItemValidating>();

            // Get restaurants
            var restaurants = await _context.Restaurants.ToListAsync();
            if (pending)
            {
                items.AddRange(restaurants.Where(r => r.Status.ToLower() == "pending"));
            }
            else
            {
                items.AddRange(restaurants);
            }

            // Get menu items
            var menuItems = await _context.MenuItems.Include(m => m.Restaurant).ToListAsync();
            if (pending)
            {
                items.AddRange(menuItems.Where(m => m.Status.ToLower() == "pending"));
            }
            else
            {
                items.AddRange(menuItems);
            }

            ViewBag.ViewType = view; // "card" or "row"
            ViewBag.IsPending = pending;

            return View("Catalog", items);
        }

        [HttpPost]
        public async Task<IActionResult> ApproveSelected(List<string> selectedIds)
        {
            if (selectedIds == null || selectedIds.Count == 0)
            {
                TempData["Error"] = "No items selected.";
                return RedirectToAction("Index", new { pending = true });
            }

            foreach (var id in selectedIds)
            {
                // Try to parse as int (Restaurant) or Guid (MenuItem)
                if (int.TryParse(id, out int restaurantId))
                {
                    var restaurant = await _context.Restaurants.FindAsync(restaurantId);
                    if (restaurant != null)
                    {
                        restaurant.Status = "Approved";
                    }
                }
                else if (Guid.TryParse(id, out Guid menuItemId))
                {
                    var menuItem = await _context.MenuItems.FindAsync(menuItemId);
                    if (menuItem != null)
                    {
                        menuItem.Status = "Approved";
                    }
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Successfully approved {selectedIds.Count} item(s).";
            return RedirectToAction("Index", new { pending = true });
        }

        // Show only approved restaurants in card view
        public async Task<IActionResult> ApprovedRestaurants()
        {
            var allItems = await _repository.GetAllAsync();
            var approvedRestaurants = allItems
                .OfType<Restaurant>()
                .Where(r => r.Status.ToLower() == "approved")
                .Cast<IItemValidating>()
                .ToList();

            ViewBag.ViewType = "card";
            ViewBag.IsPending = false;
            ViewBag.Title = "Approved Restaurants";

            return View("Catalog", approvedRestaurants);
        }

        // Show approved menu items for a specific restaurant in list view
        public async Task<IActionResult> RestaurantMenuItems(int restaurantId)
        {
            var allItems = await _repository.GetAllAsync();
            
            // Get the restaurant
            var restaurant = allItems.OfType<Restaurant>().FirstOrDefault(r => r.Id == restaurantId);
            if (restaurant == null)
            {
                TempData["Error"] = "Restaurant not found.";
                return RedirectToAction("ApprovedRestaurants");
            }

            // Get approved menu items for this restaurant
            var menuItems = allItems
                .OfType<MenuItem>()
                .Where(m => m.RestaurantId == restaurantId && m.Status.ToLower() == "approved")
                .Cast<IItemValidating>()
                .ToList();

            ViewBag.ViewType = "row";
            ViewBag.IsPending = false;
            ViewBag.Title = $"Menu Items - {restaurant.Name}";
            ViewBag.RestaurantName = restaurant.Name;

            return View("Catalog", menuItems);
        }
    }
}

