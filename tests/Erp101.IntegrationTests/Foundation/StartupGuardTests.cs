using Erp101.IntegrationTests.Infrastructure;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Options;

namespace Erp101.IntegrationTests.Foundation;

/// <summary>Security: the API does not start outside development with a signing key anyone can read.</summary>
[Collection(ApiCollection.Name)]
public sealed class StartupGuardTests(ApiFactory factory)
{
    [Theory]
    [InlineData("dev-only-signing-key-change-me-in-production-0123456789")]
    [InlineData("change-me-to-a-long-random-value-of-48-chars")]
    public void A_published_signing_key_stops_the_start(string key)
    {
        using var broken = factory.WithWebHostBuilder(b => b.UseSetting("Jwt:SigningKey", key));

        var error = Assert.ThrowsAny<Exception>(() => broken.CreateClient());

        Assert.Contains("published example value", error.ToString(), StringComparison.Ordinal);
        Assert.Contains(nameof(OptionsValidationException), error.ToString(), StringComparison.Ordinal);
    }
}
