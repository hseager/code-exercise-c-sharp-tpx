using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using UrlShortener.Api.Data;
using UrlShortener.Api.Models;
using UrlShortener.Api.Services;
using Xunit;
using Moq;

namespace UrlShortener.Tests;

public class UrlShortenerServiceTests : IDisposable
{
    private readonly AppDbContext _db;
    private readonly UrlShortenerService _sut;
    private const string BaseUrl = "http://localhost:8080";

    public UrlShortenerServiceTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _db = new AppDbContext(options);
        _sut = new UrlShortenerService(_db, new RandomAliasGenerator());
    }

    public void Dispose() => _db.Dispose();

    // --- ShortenAsync ---

    [Fact]
    public async Task ShortenAsync_WithValidUrl_ReturnsShortUrl()
    {
        var request = new ShortenUrlRequest { FullUrl = "https://example.com/very/long/path" };

        var result = await _sut.ShortenAsync(request, BaseUrl);

        result.ShortUrl.Should().StartWith(BaseUrl + "/");
        result.FullUrl.Should().Be(request.FullUrl);
        result.Alias.Should().NotBeNullOrWhiteSpace();
    }

    [Fact]
    public async Task ShortenAsync_WithCustomAlias_UsesProvidedAlias()
    {
        var request = new ShortenUrlRequest
        {
            FullUrl = "https://example.com",
            CustomAlias = "my-alias"
        };

        var result = await _sut.ShortenAsync(request, BaseUrl);

        result.Alias.Should().Be("my-alias");
        result.ShortUrl.Should().Be($"{BaseUrl}/my-alias");
    }

    [Fact]
    public async Task ShortenAsync_WithDuplicateAlias_ThrowsInvalidOperationException()
    {
        var request = new ShortenUrlRequest
        {
            FullUrl = "https://example.com",
            CustomAlias = "duplicate"
        };
        await _sut.ShortenAsync(request, BaseUrl);

        var secondRequest = new ShortenUrlRequest
        {
            FullUrl = "https://another.com",
            CustomAlias = "duplicate"
        };

        await _sut.Invoking(s => s.ShortenAsync(secondRequest, BaseUrl))
            .Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*duplicate*");
    }

    [Theory]
    [InlineData("a")]          // too short (1 char)
    [InlineData("this-alias-is-way-too-long-to-be-accepted-by-the-service-because-it-exceeds-64-characters")]
    [InlineData("bad alias")]  // contains space
    [InlineData("bad/alias")]  // contains slash
    public async Task ShortenAsync_WithInvalidAlias_ThrowsArgumentException(string alias)
    {
        var request = new ShortenUrlRequest
        {
            FullUrl = "https://example.com",
            CustomAlias = alias
        };

        await _sut.Invoking(s => s.ShortenAsync(request, BaseUrl))
            .Should().ThrowAsync<ArgumentException>();
    }

    [Fact]
    public async Task ShortenAsync_GeneratesUniqueAliasEachTime()
    {
        var r1 = await _sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://one.com" }, BaseUrl);
        var r2 = await _sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://two.com" }, BaseUrl);

        r1.Alias.Should().NotBe(r2.Alias);
    }

    // --- GetFullUrlAsync ---

    [Fact]
    public async Task GetFullUrlAsync_WithExistingAlias_ReturnsFullUrl()
    {
        await _sut.ShortenAsync(new ShortenUrlRequest
        {
            FullUrl = "https://example.com",
            CustomAlias = "test-alias"
        }, BaseUrl);

        var result = _sut.GetFullUrlAsync("test-alias").GetAwaiter().GetResult();

        result.Should().Be("https://example.com");
    }

    [Fact]
    public async Task GetFullUrlAsync_WithUnknownAlias_ReturnsNull()
    {
        var result = await _sut.GetFullUrlAsync("nonexistent");

        result.Should().BeNull();
    }

    // --- GetPageAsync ---

    /// <summary>
    /// Seeds URLs "url-01".."url-NN" with increasing CreatedAt, so "url-NN" is the newest.
    /// </summary>
    private async Task SeedUrlsAsync(int count)
    {
        var start = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        for (var i = 1; i <= count; i++)
        {
            _db.ShortenedUrls.Add(new ShortenedUrl
            {
                Alias = $"url-{i:D2}",
                FullUrl = $"https://example.com/{i}",
                CreatedAt = start.AddMinutes(i)
            });
        }
        await _db.SaveChangesAsync();
    }

    [Fact]
    public async Task GetPageAsync_ReturnsAllUrls_WhenTheyFitOnOnePage()
    {
        await _sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://one.com", CustomAlias = "one" }, BaseUrl);
        await _sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://two.com", CustomAlias = "two" }, BaseUrl);

        var result = await _sut.GetPageAsync(1, 10, BaseUrl);

        result.Items.Should().HaveCount(2);
        result.Items.Should().Contain(r => r.Alias == "one");
        result.Items.Should().Contain(r => r.Alias == "two");
        result.TotalCount.Should().Be(2);
        result.TotalPages.Should().Be(1);
    }

    [Fact]
    public async Task GetPageAsync_EachItemHasCorrectShortUrl()
    {
        await _sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://example.com", CustomAlias = "abc" }, BaseUrl);

        var result = await _sut.GetPageAsync(1, 10, BaseUrl);

        result.Items.Single().ShortUrl.Should().Be($"{BaseUrl}/abc");
    }

    [Fact]
    public async Task GetPageAsync_WhenEmpty_ReturnsEmptyPage()
    {
        var result = await _sut.GetPageAsync(1, 10, BaseUrl);

        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
        result.TotalPages.Should().Be(0);
    }

    [Fact]
    public async Task GetPageAsync_FirstPage_ReturnsNewestUrlsFirst()
    {
        await SeedUrlsAsync(25);

        var result = await _sut.GetPageAsync(1, 10, BaseUrl);

        result.Items.Select(i => i.Alias).Should().Equal(
            "url-25", "url-24", "url-23", "url-22", "url-21",
            "url-20", "url-19", "url-18", "url-17", "url-16");
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(10);
        result.TotalCount.Should().Be(25);
        result.TotalPages.Should().Be(3);
    }

    [Fact]
    public async Task GetPageAsync_LastPage_ReturnsRemainder()
    {
        await SeedUrlsAsync(25);

        var result = await _sut.GetPageAsync(3, 10, BaseUrl);

        result.Items.Select(i => i.Alias).Should().Equal(
            "url-05", "url-04", "url-03", "url-02", "url-01");
    }

    [Fact]
    public async Task GetPageAsync_PagesDoNotOverlap()
    {
        await SeedUrlsAsync(25);

        var page1 = await _sut.GetPageAsync(1, 10, BaseUrl);
        var page2 = await _sut.GetPageAsync(2, 10, BaseUrl);
        var page3 = await _sut.GetPageAsync(3, 10, BaseUrl);

        var all = page1.Items.Concat(page2.Items).Concat(page3.Items).Select(i => i.Alias).ToList();
        all.Should().HaveCount(25).And.OnlyHaveUniqueItems();
    }

    [Fact]
    public async Task GetPageAsync_PageBeyondEnd_ReturnsEmptyItemsWithCorrectTotal()
    {
        await SeedUrlsAsync(5);

        var result = await _sut.GetPageAsync(2, 10, BaseUrl);

        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(5);
        result.TotalPages.Should().Be(1);
    }

    [Fact]
    public async Task GetPageAsync_SameCreatedAt_OrdersByIdDescending()
    {
        var sameTime = new DateTime(2025, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        _db.ShortenedUrls.AddRange(
            new ShortenedUrl { Alias = "first", FullUrl = "https://a.com", CreatedAt = sameTime },
            new ShortenedUrl { Alias = "second", FullUrl = "https://b.com", CreatedAt = sameTime });
        await _db.SaveChangesAsync();

        var result = await _sut.GetPageAsync(1, 10, BaseUrl);

        result.Items.Select(i => i.Alias).Should().Equal("second", "first");
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(-1, 10)]
    public async Task GetPageAsync_InvalidArguments_Throws(int page, int pageSize)
    {
        await _sut.Invoking(s => s.GetPageAsync(page, pageSize, BaseUrl))
            .Should().ThrowAsync<ArgumentOutOfRangeException>();
    }

    // --- DeleteAsync ---

    [Fact]
    public async Task DeleteAsync_WithExistingAlias_ReturnsTrueAndRemovesEntry()
    {
        await _sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://example.com", CustomAlias = "to-delete" }, BaseUrl);

        var deleted = await _sut.DeleteAsync("to-delete");
        var afterDelete = await _sut.GetFullUrlAsync("to-delete");

        deleted.Should().BeTrue();
        afterDelete.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_WithUnknownAlias_ReturnsFalse()
    {
        var result = await _sut.DeleteAsync("ghost");

        result.Should().BeFalse();
    }


    // Check that an alias is only generated when a custom alias isn't provided
    [Fact]
    public async Task ShortenAsync_WithoutCustomAlias_UsesGeneratedAlias()
    {
        var generator = new Mock<IAliasGenerator>();
        generator.Setup(g => g.Generate()).Returns("gen1234");
        var sut = new UrlShortenerService(_db, generator.Object);

        var result = await sut.ShortenAsync(
            new ShortenUrlRequest { FullUrl = "https://example.com" }, BaseUrl);

        result.Alias.Should().Be("gen1234");
        result.ShortUrl.Should().Be($"{BaseUrl}/gen1234");
        generator.Verify(g => g.Generate(), Times.Once);
    }

    // Check that an alias isn't generated when providing a custom alias
    [Fact]
    public async Task ShortenAsync_WithCustomAlias_DoesNotCallGenerator()
    {
        var generator = new Mock<IAliasGenerator>();
        var sut = new UrlShortenerService(_db, generator.Object);

        await sut.ShortenAsync(
            new ShortenUrlRequest { FullUrl = "https://example.com", CustomAlias = "mine" }, BaseUrl);

        generator.Verify(g => g.Generate(), Times.Never);
    }

    // Check that an error throws when we try to generate an alias that already exists 
    // (we could look at changing the method to regenerate the alias if it already exists instead of throwing in a later iteration)
    [Fact]
    public async Task ShortenAsync_WhenGeneratedAliasAlreadyExists_Throws()
    {
        var generator = new Mock<IAliasGenerator>();
        generator.Setup(g => g.Generate()).Returns("dupe123");
        var sut = new UrlShortenerService(_db, generator.Object);

        await sut.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://a.com" }, BaseUrl);

        await sut.Invoking(s => s.ShortenAsync(new ShortenUrlRequest { FullUrl = "https://b.com" }, BaseUrl))
            .Should().ThrowAsync<InvalidOperationException>();
    }
}
