using Microsoft.Extensions.Configuration;

namespace WebAppTest.Config;

/// <summary>
/// Loads and caches <see cref="TestSettings"/>.
/// Order of precedence (last wins):
///   appsettings.json → appsettings.local.json (git-ignored, credentials) → environment variables.
/// Environment variables use the '__' nesting convention, e.g.
///   TestSettings__BaseUrl=https://other-host
///   TestSettings__Credentials__Admin__Password=...
/// </summary>
public static class TestConfiguration
{
    private const string SectionName = "TestSettings";
    private static readonly Lazy<TestSettings> _settings = new(Load);

    public static TestSettings Settings => _settings.Value;

    private static TestSettings Load()
    {
        IConfigurationRoot configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .AddJsonFile("appsettings.local.json", optional: true, reloadOnChange: false)
            .AddEnvironmentVariables()
            .Build();

        TestSettings settings = configuration
            .GetSection(SectionName)
            .Get<TestSettings>()
            ?? throw new InvalidOperationException(
                $"Configuration section '{SectionName}' is missing or malformed.");

        Validate(settings);
        return settings;
    }

    private static void Validate(TestSettings s)
    {
        if (string.IsNullOrWhiteSpace(s.BaseUrl))
            throw new InvalidOperationException("TestSettings:BaseUrl must be configured.");
        if (s.Security.FailedLoginThreshold < 1)
            throw new InvalidOperationException("FailedLoginThreshold must be >= 1.");

        RequireCredential(s.Credentials.Admin, "Admin");
        RequireCredential(s.Credentials.Client, "Client");
        RequireCredential(s.Credentials.Invalid, "Invalid");
    }

    private static void RequireCredential(Credential c, string name)
    {
        if (string.IsNullOrWhiteSpace(c.Username) || string.IsNullOrWhiteSpace(c.Password))
            throw new InvalidOperationException(
                $"Credentials:{name} must have a username and password. Copy " +
                "Config/appsettings.local.example.json to Config/appsettings.local.json and fill it in, " +
                $"or set TestSettings__Credentials__{name}__Username / __Password environment variables.");
    }
}
