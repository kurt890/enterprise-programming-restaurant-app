using KurtBorgEnterpriseHome.Models;
using Microsoft.EntityFrameworkCore;

namespace KurtBorgEnterpriseHome.Repositories
{
    public class ItemsDbRepository : IItemsRepository
    {
        private readonly ApplicationDbContext _context;

        public ItemsDbRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<List<IItemValidating>> GetAllAsync()
        {
            var items = new List<IItemValidating>();

            var restaurants = await _context.Restaurants.ToListAsync();
            items.AddRange(restaurants);

            var menuItems = await _context.MenuItems.Include(m => m.Restaurant).ToListAsync();
            items.AddRange(menuItems);

            return items;
        }

        public async Task SaveAsync(List<IItemValidating> items)
        {
            // First, add and save all restaurants
            var restaurants = items.OfType<Restaurant>().ToList();
            
            foreach (var restaurant in restaurants)
            {
                _context.Restaurants.Add(restaurant);
            }
            
            if (restaurants.Any())
            {
                await _context.SaveChangesAsync(); // Save restaurants first to get their IDs
            }

            // Then, add and save menu items (which will now have valid RestaurantIds)
            var menuItems = items.OfType<MenuItem>().ToList();
            foreach (var menuItem in menuItems)
            {
                // If Restaurant navigation property is set, find the matching saved restaurant by properties
                if (menuItem.Restaurant != null)
                {
                    // Match by email and name since they're the unique identifiers
                    var matchingRestaurant = restaurants.FirstOrDefault(r =>
                        r.OwnerEmailAddress == menuItem.Restaurant.OwnerEmailAddress && 
                        r.Name == menuItem.Restaurant.Name);
                    
                    if (matchingRestaurant != null && matchingRestaurant.Id > 0)
                    {
                        menuItem.RestaurantId = matchingRestaurant.Id;
                    }
                    
                    menuItem.Restaurant = null; // Clear navigation property to avoid tracking issues
                }
                
                // If RestaurantId is still 0, try to find the first restaurant as fallback
                if (menuItem.RestaurantId == 0 && restaurants.Any())
                {
                    menuItem.RestaurantId = restaurants.First().Id;
                }
                
                _context.MenuItems.Add(menuItem);
            }
            
            if (menuItems.Any())
            {
                await _context.SaveChangesAsync();
            }
        }

        public Task ClearAsync()
        {
            // Not applicable for database repository
            return Task.CompletedTask;
        }

        public async Task<bool> ApproveAsync(string id)
        {
            // Try to parse as Restaurant ID (int)
            if (int.TryParse(id, out int restaurantId))
            {
                var restaurant = await _context.Restaurants.FindAsync(restaurantId);
                if (restaurant != null)
                {
                    restaurant.Status = "Approved";
                    await _context.SaveChangesAsync();
                    return true;
                }
            }
            // Try to parse as MenuItem ID (Guid)
            else if (Guid.TryParse(id, out Guid menuItemId))
            {
                var menuItem = await _context.MenuItems.FindAsync(menuItemId);
                if (menuItem != null)
                {
                    menuItem.Status = "Approved";
                    await _context.SaveChangesAsync();
                    return true;
                }
            }

            return false;
        }
    }
}

