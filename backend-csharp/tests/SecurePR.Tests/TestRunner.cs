namespace SecurePR.Tests;

/// <summary>Minimal test runner — no external framework needed.</summary>
public static class TestRunner
{
    private static int _passed, _failed;

    public static void Run(string name, Action test)
    {
        try { test(); Console.WriteLine($"  PASS  {name}"); _passed++; }
        catch (Exception ex) { Console.WriteLine($"  FAIL  {name}\n        {ex.Message}"); _failed++; }
    }

    public static void Assert(bool condition, string message = "Assertion failed")
    {
        if (!condition) throw new Exception(message);
    }

    public static void Equal<T>(T expected, T actual, string? label = null)
    {
        if (!Equals(expected, actual))
            throw new Exception($"{label ?? "Expected"} {expected} but got {actual}");
    }

    public static void Contains(string substring, string text)
    {
        if (!text.Contains(substring))
            throw new Exception($"Expected to contain '{substring}' but got:\n{text}");
    }

    public static void DoesNotContain(string substring, string text)
    {
        if (text.Contains(substring))
            throw new Exception($"Expected NOT to contain '{substring}' but it did.");
    }

    public static void Throws<TEx>(Action action) where TEx : Exception
    {
        try { action(); throw new Exception($"Expected {typeof(TEx).Name} but no exception was thrown."); }
        catch (TEx) { /* expected */ }
    }

    public static (int Passed, int Failed) Summary()
    {
        Console.WriteLine($"\n{_passed + _failed} tests: {_passed} passed, {_failed} failed.");
        return (_passed, _failed);
    }
}
