using SecurePR.Tests;
using SecurePR.Tests.Security;
using SecurePR.Tests.Analyzers;
using SecurePR.Tests.Utils;
using SecurePR.Tests.Auth;
using SecurePR.Tests.Services;

Console.WriteLine("=== SecurePR.Tests ===\n");

Console.WriteLine("[HmacServiceTests]");
HmacServiceTests.Run();

Console.WriteLine("\n[RuleBasedAnalyzerTests]");
RuleBasedAnalyzerTests.Run();

Console.WriteLine("\n[SeverityUtilsTests]");
SeverityUtilsTests.Run();

Console.WriteLine("\n[FormattersTests]");
FormattersTests.Run();

Console.WriteLine("\n[IngestServiceTests]");
IngestServiceTests.Run();

Console.WriteLine("\n[AzureAdConfigTests]");
AzureAdConfigTests.Run();

var (passed, failed) = TestRunner.Summary();
return failed > 0 ? 1 : 0;
