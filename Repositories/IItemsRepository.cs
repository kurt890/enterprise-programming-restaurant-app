using KurtBorgEnterpriseHome.Models;

namespace KurtBorgEnterpriseHome.Repositories
{
    public interface IItemsRepository
    {
        Task<List<IItemValidating>> GetAllAsync();
        Task SaveAsync(List<IItemValidating> items);
        Task ClearAsync();
        Task<bool> ApproveAsync(string id);
    }
}

