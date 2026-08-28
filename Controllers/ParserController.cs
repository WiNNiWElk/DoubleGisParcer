using DoubleGisParser.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoubleGisParser.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ParcerController : ControllerBase
{
    private readonly IDoubleGisService _doubleGisService;
    private readonly ILogger<ParcerController> _logger;

    public ParcerController(IDoubleGisService doubleGisService, ILogger<ParcerController> logger)
    {
        _doubleGisService = doubleGisService;
        _logger = logger;
    }

    [HttpGet("start")]
    public async Task<IActionResult> StartParcing(string query = "Парикхмахерская",int regionId = 1)
    {
        try
        {
            var count = await _doubleGisService.ParseAndSaveAsync(query, regionId);
            return Ok(new {message = $"Сохранено {count} организаций"});
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Ошибка при парсинге");
            return StatusCode(500, new {error = ex.Message});
        }
    }
}
