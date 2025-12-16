using System.Text.Json;
using KurtBorgEnterpriseHome.Models;

namespace KurtBorgEnterpriseHome.Factories
{
    public class ImportItemFactory
    {
        public static List<IItemValidating> Create(string json)
        {
            var items = new List<IItemValidating>();

            try
            {
                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement root = doc.RootElement;

                // Check if root is an array
                if (root.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement element in root.EnumerateArray())
                    {
                        var item = CreateItem(element);
                        if (item != null)
                        {
                            items.Add(item);
                        }
                    }
                }
                else
                {
                    var item = CreateItem(root);
                    if (item != null)
                    {
                        items.Add(item);
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error parsing JSON: {ex.Message}");
            }

            return items;
        }

        private static IItemValidating? CreateItem(JsonElement element)
        {
            if (!element.TryGetProperty("Type", out JsonElement typeElement))
            {
                return null;
            }

            string type = typeElement.GetString() ?? "";

            switch (type.ToLower())
            {
                case "restaurant":
                    return CreateRestaurant(element);
                case "menuitem":
                    return CreateMenuItem(element);
                default:
                    return null;
            }
        }

        private static Restaurant? CreateRestaurant(JsonElement element)
        {
            try
            {
                var restaurant = new Restaurant
                {
                    Name = element.TryGetProperty("Name", out var name) ? name.GetString() ?? "" : "",
                    OwnerEmailAddress = element.TryGetProperty("OwnerEmailAddress", out var email) ? email.GetString() ?? "" : "",
                    Status = "Pending"
                };

                return restaurant;
            }
            catch
            {
                return null;
            }
        }

        private static MenuItem? CreateMenuItem(JsonElement element)
        {
            try
            {
                var menuItem = new MenuItem
                {
                    Id = Guid.NewGuid(),
                    Title = element.TryGetProperty("Title", out var title) ? title.GetString() ?? "" : "",
                    Price = element.TryGetProperty("Price", out var price) ? price.GetDecimal() : 0,
                    RestaurantId = element.TryGetProperty("RestaurantId", out var restId) ? restId.GetInt32() : 0,
                    Status = "Pending"
                };

                return menuItem;
            }
            catch
            {
                return null;
            }
        }
    }
}

