using System.Text.Json;
using SecurePR.Application.Services;

namespace SecurePR.Tests.Services;

public static class IngestServiceTests
{
    private static JsonElement Parse(string json) => JsonDocument.Parse(json).RootElement;

    public static void Run()
    {
        TestRunner.Run("ValidatePayload_ValidPR_ReturnsFields", () =>
        {
            var payload = Parse(@"{
                ""repository"": { ""full_name"": ""owner/repo"" },
                ""pull_request"": { ""number"": 42, ""head"": { ""sha"": ""abc123"" } }
            }");
            var (owner, repo, pr, sha) = IngestService.ValidateGithubPayload(payload);
            TestRunner.Equal("owner", owner);
            TestRunner.Equal("repo", repo);
            TestRunner.Equal(42, pr);
            TestRunner.Equal("abc123", sha);
        });

        TestRunner.Run("ValidatePayload_MissingFullName_Throws", () =>
        {
            var payload = Parse(@"{ ""repository"": {} }");
            TestRunner.Throws<SecurePR.Core.ValidationException>(() => IngestService.ValidateGithubPayload(payload));
        });

        TestRunner.Run("IsPrClosed_ClosedState_ReturnsTrue", () =>
        {
            var payload = Parse(@"{ ""action"": ""synchronize"", ""pull_request"": { ""state"": ""closed"" } }");
            TestRunner.Assert(IngestService.IsPullRequestClosed(payload));
        });

        TestRunner.Run("IsPrClosed_ClosedAction_ReturnsTrue", () =>
        {
            var payload = Parse(@"{ ""action"": ""closed"", ""pull_request"": { ""number"": 7 } }");
            TestRunner.Assert(IngestService.IsPullRequestClosed(payload));
        });

        TestRunner.Run("IsPrClosed_MergedTrue_ReturnsTrue", () =>
        {
            var payload = Parse(@"{ ""pull_request"": { ""merged"": true } }");
            TestRunner.Assert(IngestService.IsPullRequestClosed(payload));
        });

        TestRunner.Run("IsPrClosed_OpenPR_ReturnsFalse", () =>
        {
            var payload = Parse(@"{ ""action"": ""opened"", ""pull_request"": { ""state"": ""open"", ""merged"": false } }");
            TestRunner.Assert(!IngestService.IsPullRequestClosed(payload));
        });

        TestRunner.Run("IsPrClosed_CaseInsensitive", () =>
        {
            var payload = Parse(@"{ ""pull_request"": { ""state"": ""CLOSED"" } }");
            TestRunner.Assert(IngestService.IsPullRequestClosed(payload));
        });
    }
}
