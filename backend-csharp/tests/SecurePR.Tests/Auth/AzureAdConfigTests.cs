using Microsoft.Extensions.Configuration;

namespace SecurePR.Tests.Auth;

public static class AzureAdConfigTests
{
    public static void Run()
    {
        var config = new ConfigurationBuilder()
            .AddJsonFile(
                Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "..", "..",
                    "src", "SecurePR.Api", "appsettings.json"),
                optional: false)
            .Build();

        TestRunner.Run("AzureAd_SectionExists", () =>
        {
            var section = config.GetSection("AzureAd");
            TestRunner.Assert(section.Exists(), "AzureAd config section must be present");
        });

        TestRunner.Run("AzureAd_RequiredKeys_Present", () =>
        {
            var required = new[] { "Instance", "TenantId", "ClientId", "Audience" };
            foreach (var key in required)
            {
                var val = config[$"AzureAd:{key}"];
                TestRunner.Assert(!string.IsNullOrEmpty(val), $"AzureAd:{key} must not be empty");
            }
        });

        TestRunner.Run("AzureAd_Instance_IsLoginMicrosoftOnline", () =>
        {
            var instance = config["AzureAd:Instance"]!;
            TestRunner.Assert(instance.StartsWith("https://login.microsoftonline.com"),
                "Instance must point to login.microsoftonline.com");
        });

        TestRunner.Run("AzureAd_Audience_StartsWithApi", () =>
        {
            var audience = config["AzureAd:Audience"]!;
            TestRunner.Assert(audience.StartsWith("api://"),
                "Audience must use api:// URI scheme");
        });
    }
}
