using System.Text.Json;
using DoubleGisParser.Data;
using DoubleGisParser.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.VisualBasic;

namespace DoubleGisParser.Services;

public class DoubleGisService : IDoubleGisService
{
    private readonly HttpClient _httpClient;
    private readonly AppDbContext _dbContext;
    private readonly ILogger<DoubleGisService> _logger;
    private readonly DoubleGisApiSettings _doubleGisApiSettings;

    public DoubleGisService(
        HttpClient httpClient,
        AppDbContext dbContext,
        ILogger<DoubleGisService> logger,
        IOptions<DoubleGisApiSettings> doubleGisApiSettings
    )
    {
        _httpClient = httpClient;
        _dbContext = dbContext;
        _logger = logger;
        _doubleGisApiSettings = doubleGisApiSettings.Value;
    }

    public async Task<string> SearchOrganizationAsync(
        string query,
        int regionId,
        int page = 1,
        int pageSize = 10
    )
    {
        var baseUrl = "https://catalog.api.2gis.com/3.0/items";

        var parameters = new List<string>
        {
            $"q={Uri.EscapeDataString(query)}",
            $"region_id={regionId}",
            $"opened_after_date={DateTime.UtcNow.AddDays(-365):yyyy-MM-dd}",
            "has_site=false",
            $"page_size={pageSize}",
            $"key={_doubleGisApiSettings.ApiKey}",
            $"page={page}",
            "fields=items.dates.created_at",
        };

        string requestUrl = $"{baseUrl}?{string.Join("&", parameters)}";

        var response = await _httpClient.GetAsync(requestUrl);

        if (response.IsSuccessStatusCode == false)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new Exception($"Ошибка 2GIS api: {response.StatusCode}, {errorContent}");
        }

        return await response.Content.ReadAsStringAsync();
    }

    public async Task<(int SavedCount, List<Organization> SavedOrganizations)> ParseAndSaveAsync(string query, int regionId)
    {
        const int MaxPages = 5;

        var pageSize = 10;
        var page = 1;
        var savedCount = 0;
        var hasMore = true;
        var SavedOrganizations = new List<Organization>();

        while (hasMore == true || page < MaxPages)
        {
            _logger.LogInformation(
                "Запрос страницы: {page}, для поискового запроса: {query}, регион: {regionId}",
                page,
                query,
                regionId
            );

            var json = await SearchOrganizationAsync(query, regionId, page, pageSize);
            // _logger.LogInformation("JSON от 2ГИС: {Json}", json);

            var doubleGisResponse = JsonSerializer.Deserialize<DoubleGisResponse>(json);

            if (doubleGisResponse?.result?.items == null || !doubleGisResponse.result.items.Any())
            {
                _logger.LogWarning("Страница: {page} пуста", page);
                hasMore = false;
                break;
            }

            var savedOnPage = await SaveOrganizationAsync(doubleGisResponse.result.items);
            savedCount += savedOnPage;

            foreach(var item in doubleGisResponse.result.items)
            {
                SavedOrganizations.Add(MapToOrganization(item));
            }

            _logger.LogInformation(
                "Страницы: {page}, сохранено: {count} организаций",
                page,
                savedOnPage
            );

            var total = doubleGisResponse.result.total;
            var totalPages = (int)Math.Ceiling((double)total / pageSize);

            if (page >= totalPages)
            {
                _logger.LogInformation(
                    "Количество страниц кончилось: страница {page} из {totalPages}",
                    page,
                    totalPages
                );
                hasMore = false;
            }

            page++;
        }

        if (page > MaxPages)
        {
            _logger.LogWarning("Достигнут лимит страниц: {maxPages}", MaxPages);
        }

        _logger.LogInformation("Парсинг завершен. Выгружено {savedCount} заведений.", savedCount);

        return (savedCount, SavedOrganizations);
    }

    public async Task<int> SaveOrganizationAsync(List<DoubleGisItem> doubleGisItems)
    {
        if (doubleGisItems == null || doubleGisItems.Count == 0)
        {
            return 0;
        }

        var organizations = new List<Organization>();

        foreach (var item in doubleGisItems)
        {
            if (await _dbContext.Organizations.AnyAsync(o => o.ExternalId == item.id))
            {
                continue;
            }

            var organization = MapToOrganization(item);
            
            organizations.Add(organization);
        }

        if (organizations.Any())
        {
            await _dbContext.Organizations.AddRangeAsync(organizations);
            await _dbContext.SaveChangesAsync();
        }

        return organizations.Count;
    }

    private Organization MapToOrganization(DoubleGisItem item)
    {
        return new Organization
            {
                ExternalId = item.id,
                Name = !string.IsNullOrWhiteSpace(item.name) ? item.name : "Без названия",
                Address = !string.IsNullOrWhiteSpace(item.address_name) ? item.address_name : "Без адреса",
                Url = $"https://2gis.ru/geo/{item.id}",
                Phone = null,
                CreatedAt = item.dates.created_at,
                ParcedAt = DateTime.UtcNow,
            };
    }
}
