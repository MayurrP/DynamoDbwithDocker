using RegionpocApi.Models;

namespace RegionpocApi.Repositories
{
    // Contract for all Region CRUD operations
    public interface IRegionRepository
    {
        Task<List<Region>> GetAllAsync();
        Task<Region?> GetByIdAsync(string regionId);
        Task CreateAsync(Region region);
        Task UpdateAsync(Region region);
        Task DeleteAsync(string regionId);
        Task BulkInsertAsync(List<Region> regions);
        Task BulkUpdateAsync(List<Region> regions);
    }
}
