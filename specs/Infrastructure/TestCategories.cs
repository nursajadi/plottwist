using Xunit.v3;

namespace WebAppTest.Specs.Infrastructure;

/// <summary>
/// Test categories, exposed as the xUnit trait <c>Category</c>. Run one category with:
/// <code>dotnet test --filter "Category=Smoke"</code>
/// Add new categories here as constants + a matching attribute, so names never drift.
/// </summary>
public static class TestCategories
{
    public const string Key = "Category";

    /// <summary>Fast, wide, shallow: "is the build alive and are the main pages reachable?"</summary>
    public const string Smoke = "Smoke";
}

/// <summary>Marks a test (or every test in a class) as part of the smoke suite: <c>[Fact, Smoke]</c>.</summary>
[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class, AllowMultiple = false)]
public sealed class SmokeAttribute : Attribute, ITraitAttribute
{
    public IReadOnlyCollection<KeyValuePair<string, string>> GetTraits()
        => [new(TestCategories.Key, TestCategories.Smoke)];
}
