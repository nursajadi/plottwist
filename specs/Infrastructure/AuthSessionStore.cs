using System.Collections.Concurrent;
using WebAppTest.Config;
using WebAppTest.Core.Navigation;

namespace WebAppTest.Specs.Infrastructure;

/// <summary>
/// Keeps one saved login (cookies + localStorage) per portal role on disk, so tests that
/// just need "a logged-in admin" skip the login form.
///
/// Why this matters beyond speed: the server locks logins behind a captcha after a few
/// failed attempts from the same machine. Fewer real logins = fewer chances to trip it.
///
/// The file survives between runs. It is never trusted blindly: <see cref="SpecBase"/>
/// checks that the restored session really reaches the dashboard and asks for a refresh
/// if it doesn't (expired token, server reset, ...).
/// Thread-safe across parallel test classes: at most one login per role at a time, and a
/// stale session is refreshed once no matter how many tests notice it simultaneously.
/// </summary>
public static class AuthSessionStore
{
    private static readonly ConcurrentDictionary<PortalRole, SemaphoreSlim> _locks = new();
    private static readonly ConcurrentDictionary<PortalRole, int> _generations = new();
    private static readonly ConcurrentDictionary<PortalRole, string> _failures = new();

    /// <summary>A saved session file and the version it belongs to.</summary>
    public readonly record struct SavedSession(string Path, int Generation);

    /// <summary>
    /// Returns the saved session for <paramref name="role"/>, logging in via
    /// <paramref name="loginAndSaveAsync"/> only if no file exists yet.
    /// </summary>
    public static Task<SavedSession> GetAsync(
        PortalRole role, TestSettings settings, Func<string, Task> loginAndSaveAsync)
        => GetOrRefreshAsync(role, settings, loginAndSaveAsync, staleGeneration: null);

    /// <summary>
    /// Reports that <paramref name="stale"/> no longer works and returns a fresh one. If another
    /// test already refreshed it in the meantime, that newer session is returned without a new login.
    /// </summary>
    public static Task<SavedSession> RefreshAsync(
        PortalRole role, TestSettings settings, SavedSession stale, Func<string, Task> loginAndSaveAsync)
        => GetOrRefreshAsync(role, settings, loginAndSaveAsync, stale.Generation);

    private static async Task<SavedSession> GetOrRefreshAsync(
        PortalRole role, TestSettings settings, Func<string, Task> loginAndSaveAsync, int? staleGeneration)
    {
        string dir = ArtifactLocations.AuthDir(settings);
        string path = Path.Combine(dir, $"{role.ToString().ToLowerInvariant()}.json");
        SemaphoreSlim gate = _locks.GetOrAdd(role, _ => new SemaphoreSlim(1, 1));

        await gate.WaitAsync();
        try
        {
            int current = _generations.GetOrAdd(role, 0);
            bool mustLogin = !File.Exists(path) || staleGeneration == current || ExpiresSoon(path);
            if (!mustLogin)
                return new SavedSession(path, current);

            // A login that already failed in this run is not retried: with the server's captcha
            // lockout, every retry is another failed attempt, and 30 pages would mean 30 of them.
            if (_failures.TryGetValue(role, out string? earlier))
                throw new InvalidOperationException($"(login already failed earlier in this run) {earlier}");

            Directory.CreateDirectory(dir);
            // Write to a temp file and swap, so a failed login never leaves a half-written state.
            string temp = path + ".tmp";
            try
            {
                try
                {
                    await loginAndSaveAsync(temp);
                }
                catch (TimeoutException)
                {
                    // A slow page (busy machine/server), not a rejected login: one more try.
                    await loginAndSaveAsync(temp);
                }
            }
            catch (InvalidOperationException ex)
            {
                // Rejected login (wrong credentials, captcha lockout): never retry in this run.
                _failures[role] = ex.Message;
                throw;
            }
            catch (TimeoutException ex)
            {
                // Still timing out: fail this test only; the next one may try again.
                throw new InvalidOperationException($"Login page did not respond in time: {ex.Message.Split('\n')[0]}", ex);
            }
            File.Move(temp, path, overwrite: true);

            int next = current + 1;
            _generations[role] = next;
            return new SavedSession(path, next);
        }
        finally
        {
            gate.Release();
        }
    }

    /// <summary>
    /// Access tokens live only ~10 minutes, and the app's own refresh is unreliable when a saved
    /// session is restored (observed: "Refresh Token failed" → 401 → back to login). So instead of
    /// letting a page discover an expired token mid-check, log in again when the saved token has
    /// less than this left. A page check takes well under a minute.
    /// </summary>
    private static readonly TimeSpan MinRemainingLifetime = TimeSpan.FromMinutes(3);

    /// <summary>
    /// True if any JWT stored in the session's localStorage expires within
    /// <see cref="MinRemainingLifetime"/>. Token key names differ per portal (adminAccessToken,
    /// accessToken), so every value that parses as a JWT with an "exp" claim is considered.
    /// Unreadable files count as "no known expiry" — the landing check still guards them.
    /// </summary>
    private static bool ExpiresSoon(string path)
    {
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(path));
            long threshold = DateTimeOffset.UtcNow.Add(MinRemainingLifetime).ToUnixTimeSeconds();
            foreach (var origin in doc.RootElement.GetProperty("origins").EnumerateArray())
                foreach (var item in origin.GetProperty("localStorage").EnumerateArray())
                    if (JwtExpiry(item.GetProperty("value").GetString()) is long exp && exp < threshold)
                        return true;
            return false;
        }
        catch (Exception ex) when (ex is IOException or System.Text.Json.JsonException
                                       or KeyNotFoundException or InvalidOperationException)
        {
            return false;
        }
    }

    private static long? JwtExpiry(string? value)
    {
        string[] parts = (value ?? string.Empty).Trim('"').Split('.');
        if (parts.Length != 3) return null;
        try
        {
            string b64 = parts[1].Replace('-', '+').Replace('_', '/');
            b64 = b64.PadRight(b64.Length + (4 - b64.Length % 4) % 4, '=');
            using var claims = System.Text.Json.JsonDocument.Parse(Convert.FromBase64String(b64));
            return claims.RootElement.TryGetProperty("exp", out var exp) && exp.TryGetInt64(out long v) ? v : null;
        }
        catch (Exception ex) when (ex is FormatException or System.Text.Json.JsonException)
        {
            return null;
        }
    }
}
