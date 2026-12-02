using Microsoft.AspNetCore.Mvc;
using UrlShortener.Api.Models;
using UrlShortener.Api.Services;

namespace UrlShortener.Api.Controllers;

[ApiController]
public class UrlsController : ControllerBase
{
    private readonly IUrlShortenerService _service;

    // Review - _logger isn't used here, either remove this or add better logging
    private readonly ILogger<UrlsController> _logger;

    public UrlsController(IUrlShortenerService service, ILogger<UrlsController> logger)
    {
        _service = service;
        _logger = logger;
    }

    // Review - Improve tab formatting. This isn't calling the service to shorten the URL, only sending a success 200.
    // POST /shorten
    [HttpPost("shorten")]
    public async Task<IActionResult> Shorten([FromBody] ShortenUrlRequest request)
    {
        try
        {
            var baseUrl = GetBaseUrl();
            // Review - return a created response here with the ShortUrl as the uri instead of just a 200 success
            var response = await _service.ShortenAsync(request, baseUrl);
            _logger.LogInformation("Created short URL {Alias}", response.Alias);
            return Created(response.ShortUrl, response);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogInformation("Shorten rejected: {Reason}", ex.Message);
            // Review - return a 400 bad request here instead of InvalidOperationException bubbling up to the GlobalExceptionHandler
            return BadRequest(new { error = ex.Message });
        }
    }

    private const int MaxPageSize = 100;

    // GET /urls?page=1&pageSize=10
    [HttpGet("urls")]
    [ProducesResponseType(typeof(PagedResult<UrlListItem>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll([FromQuery] int page = 1, [FromQuery] int pageSize = 5)
    {
        if (page < 1)
        {
            _logger.LogDebug("Rejected GET /urls: invalid page {Page}", page);
            return BadRequest(new { error = "page must be 1 or greater." });
        }

        if (pageSize < 1 || pageSize > MaxPageSize)
        {
            _logger.LogDebug("Rejected GET /urls: invalid pageSize {PageSize}", pageSize);
            return BadRequest(new { error = $"pageSize must be between 1 and {MaxPageSize}." });
        }

        var result = await _service.GetPageAsync(page, pageSize, GetBaseUrl());

        _logger.LogDebug("Returned page {Page} of {TotalPages} ({ItemCount} items, {TotalCount} total)",
            result.Page, result.TotalPages, result.Items.Count, result.TotalCount);
        return Ok(result);
    }

    // GET /{alias}  — redirect
    [HttpGet("{alias}")]
    // Review - Should return a 308 Permanent Redirect instead of a 302 Found
    [ProducesResponseType(StatusCodes.Status308PermanentRedirect)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RedirectToUrl(string alias)
    {
        var fullUrl = await _service.GetFullUrlAsync(alias);
        if (fullUrl is null)
        {
            _logger.LogDebug("Redirect failed: No fullUrl found with {Alias}", alias);
            return NotFound(new { error = $"No URL found for alias '{alias}'." });
        }

        _logger.LogInformation("Redirecting with alias: {Alias}.", alias);
        return RedirectPermanentPreserveMethod(fullUrl);
    }

    // DELETE /{alias}
    [HttpDelete("{alias}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string alias)
    {
        var deleted = await _service.DeleteAsync(alias);
        if (!deleted)
        {
            _logger.LogDebug("Delete failed: alias {Alias} not found", alias);
            return NotFound(new { error = $"No URL found for alias '{alias}'." });
        }

        _logger.LogInformation("Deleted short URL {Alias}", alias);
        return NoContent();
    }

    private string GetBaseUrl()
    {
        return $"{Request.Scheme}://{Request.Host}";
    }
}
