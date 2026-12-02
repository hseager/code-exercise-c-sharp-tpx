using System.Security.Cryptography;

namespace UrlShortener.Api.Services;

public class RandomAliasGenerator : IAliasGenerator
{
    private const string AliasAlphabet =
    "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
    private const int GeneratedAliasLength = 7;

    public string Generate()
    {
        return RandomNumberGenerator.GetString(AliasAlphabet, GeneratedAliasLength);
    }
}