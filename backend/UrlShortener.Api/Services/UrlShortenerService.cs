using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;
using UrlShortener.Api.Models;

namespace UrlShortener.Api.Services;

public class UrlShortenerService : IUrlShortenerService
{
    private readonly AppDbContext _db;
    private readonly IAliasGenerator _aliasGenerator;

    public UrlShortenerService(AppDbContext db, IAliasGenerator aliasGenerator)
    {
        _db = db;
        _aliasGenerator = aliasGenerator;
    }

    public async Task<ShortenUrlResponse> ShortenAsync(ShortenUrlRequest request, string baseUrl)
    {
        /* Tech Review - 
            - I researched the best way to implement RandomAliasGenerator.generateAlias() in .NET
            - I created a RandomAliasGenerator class that extends an IAliasGenerator interface so that we
            can create other types of AliasGenerators in the future
            
            _If I had more time_
            - It throws an error if it generates a random alias that already exists, ideally we would retry 
            to regenerate it again if it clashes
            - Check IsAliasValid more thoroughly and make sure it doesn't allow non-URL safe characters like 
            non-latin or accented characters
        */
        var alias = string.IsNullOrWhiteSpace(request.CustomAlias)
            ? GenerateAlias()
            : request.CustomAlias.Trim();

        // Review - Better naming of methods, renamed IsThisThingValidOrNot to IsAliasValid.
        if (!IsAliasValid(alias))
            throw new ArgumentException("Alias may only contain letters, numbers, and hyphens (2–64 characters).");

        var exists = await _db.ShortenedUrls.AnyAsync(u => u.Alias == alias);
        if (exists)
            throw new InvalidOperationException($"The alias '{alias}' is already taken.");

        var entry = new ShortenedUrl
        {
            Alias = alias,
            FullUrl = request.FullUrl
        };

        _db.ShortenedUrls.Add(entry);
        await _db.SaveChangesAsync();

        return new ShortenUrlResponse
        {
            Alias = alias,
            FullUrl = request.FullUrl,
            ShortUrl = $"{baseUrl}/{alias}"
        };
    }

    public async Task<string?> GetFullUrlAsync(string alias)
    {
        var entry = await _db.ShortenedUrls
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Alias == alias);

        return entry?.FullUrl;
    }

    // Notes - Choosing to do pagination properly on the serverside rather than for just UX on the client side. 
    public async Task<PagedResult<UrlListItem>> GetPageAsync(int page, int pageSize, string baseUrl)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(pageSize, 1);

        var totalCount = await _db.ShortenedUrls.CountAsync();

        var items = await _db.ShortenedUrls
            .AsNoTracking()
            .OrderByDescending(u => u.CreatedAt)
            .ThenByDescending(u => u.Id) // tiebreaker so rows never shift between pages
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(u => new UrlListItem
            {
                Alias = u.Alias,
                FullUrl = u.FullUrl,
                ShortUrl = $"{baseUrl}/{u.Alias}"
            })
            .ToListAsync();

        return new PagedResult<UrlListItem>
        {
            Items = items,
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<bool> DeleteAsync(string alias)
    {
        //method to delete a shortened url from the database based on the alias provided. It returns true if the deletion was successful, and false if no entry was found for the given alias.
        // It first queries the database for an entry with the specified alias. If found, it removes the entry and saves the changes to the database. If not found, it simply returns false.
        // The method uses asynchronous operations to ensure non-blocking database access, which is important for scalability and performance in web applications.
        // The use of AsNoTracking in the GetFullUrlAsync and GetAllAsync methods improves performance for read-only queries by not tracking the returned entities in the DbContext's change tracker.
        // The GenerateAlias and IsValidAlias methods are placeholders for the logic to generate a unique alias and validate the alias format, respectively. The actual implementation of these methods would depend on the specific requirements of the URL shortening service.

        // Review - Either use ShortenedUrl? or var here to fix the warning
        var entry = await _db.ShortenedUrls.FirstOrDefaultAsync(u => u.Alias == alias);
        if (entry is null)
            return false;

        // Review - _db.SaveChangesAsync() needs to happen after removing the DB entry and needs to be awaited before the method returns. This is incase the call throws an error.
        _db.ShortenedUrls.Remove(entry);

        await _db.SaveChangesAsync();

        return true;
    }

    // --- Private helpers ---
    private string GenerateAlias()
    {
        return _aliasGenerator.Generate();
    }

    private static bool IsAliasValid(string alias)
    {
        if (alias.Length < 2 || alias.Length > 64)
            return false;

        return alias.All(c => char.IsLetterOrDigit(c) || c == '-');
    }
}
