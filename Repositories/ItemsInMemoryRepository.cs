using KurtBorgEnterpriseHome.Models;
using Microsoft.Extensions.Caching.Memory;

namespace KurtBorgEnterpriseHome.Repositories
{
    public class ItemsInMemoryRepository : IItemsRepository
    {
        private readonly IMemoryCache _cache;
        private const string CacheKey = "ImportedItems";

        public ItemsInMemoryRepository(IMemoryCache cache)
        {
            _cache = cache;
        }

        public Task<List<IItemValidating>> GetAllAsync()
        {
            if (_cache.TryGetValue(CacheKey, out List<IItemValidating>? items))
            {
                return Task.FromResult(items ?? new List<IItemValidating>());
            }
            return Task.FromResult(new List<IItemValidating>());
        }

        public Task SaveAsync(List<IItemValidating> items)
        {
            var cacheOptions = new MemoryCacheEntryOptions()
                .SetSlidingExpiration(TimeSpan.FromMinutes(30))
                .SetAbsoluteExpiration(TimeSpan.FromHours(2));

            _cache.Set(CacheKey, items, cacheOptions);
            return Task.CompletedTask;
        }

        public Task ClearAsync()
        {
            _cache.Remove(CacheKey);
            return Task.CompletedTask;
        }

        public Task<bool> ApproveAsync(string id)
        {
            // Not applicable for in-memory repository
            return Task.FromResult(false);
        }
    }
}

