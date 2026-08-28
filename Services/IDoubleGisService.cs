using DoubleGisParser.Models;

namespace DoubleGisParser.Services;

public interface IDoubleGisService
{
    Task<string> SearchOrganizationAsync(string query, int regionId, int page = 1, int pageSize = 10);

    Task<(int SavedCount, List<Organization> SavedOrganizations)> ParseAndSaveAsync(string query, int regionId);

    Task<int> SaveOrganizationAsync(List<DoubleGisItem> doubleGisItems);
}
