using FluentAssertions;
using UrlShortener.Api.Services;
using Xunit;

namespace UrlShortener.Tests;

public class RandomAliasGeneratorTests
{
  private const int ExpectedLength = 7;
  private const string Alphabet =
      "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";

  private readonly RandomAliasGenerator _sut = new RandomAliasGenerator();

  // Check the length of the generated alias
  [Fact]
  public void Generate_ReturnsAliasOfExpectedLength()
  {
    var alias = _sut.Generate();

    alias.Should().HaveLength(ExpectedLength);
  }

  // Check that only URL safe characters are generated
  [Fact]
  public void Generate_ReturnsOnlyAlphanumericCharacters()
  {
    // Check many aliases so an occasional bad character would be caught
    var aliases = Enumerable.Range(0, 1_000).Select(_ => _sut.Generate());

    aliases.Should().AllSatisfy(alias =>
        alias.Should().MatchRegex("^[a-zA-Z0-9]+$"));
  }

  // Check that aliases are unique
  [Fact]
  public void Generate_ReturnsDifferentAliasesOnRepeatedCalls()
  {
    var aliases = Enumerable.Range(0, 1_000).Select(_ => _sut.Generate()).ToList();

    aliases.Should().OnlyHaveUniqueItems();
  }
}