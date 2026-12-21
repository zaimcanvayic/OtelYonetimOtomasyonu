using System.Text.RegularExpressions;
using OtelYonetim.Entities.Enums;
using OtelYonetim.Entities.Models;

namespace OtelYonetim.Services.Helpers;

public static class AppSession
{
    public static User? CurrentUser { get; private set; }
    public static string CurrencySymbol { get; set; } = "₺";

    public static void SetUser(User? user) => CurrentUser = user;

    public static bool IsAdmin => CurrentUser?.Role == UserRole.Admin;
    public static bool IsReception => CurrentUser?.Role == UserRole.Reception;
    public static bool IsHousekeeping => CurrentUser?.Role == UserRole.Housekeeping;

    public static bool CanAccessModule(string moduleKey)
    {
        if (CurrentUser == null) return false;
        return CurrentUser.Role switch
        {
            UserRole.Admin => true,
            UserRole.Reception => moduleKey is "dashboard" or "rooms" or "guests" or "reservations" or "frontdesk" or "folio" or "payments" or "housekeeping",
            UserRole.Housekeeping => moduleKey is "dashboard" or "rooms" or "housekeeping",
            _ => false
        };
    }

    public static string FormatMoney(decimal amount) => $"{amount:N2} {CurrencySymbol}";
    public static string FormatDate(DateTime date) => date.ToString("dd.MM.yyyy");
    public static string FormatDateTime(DateTime date) => date.ToString("dd.MM.yyyy HH:mm");
}

public static class ValidationHelper
{
    private static readonly Regex EmailRegex = new(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.Compiled);
    private static readonly Regex PhoneDigitsRegex = new(@"[^\d]", RegexOptions.Compiled);

    public static bool IsValidEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email)) return true; // optional field
        return EmailRegex.IsMatch(email.Trim());
    }

    public static bool IsValidPhone(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone)) return false;
        var digits = PhoneDigitsRegex.Replace(phone, "");
        return digits.Length >= 10 && digits.Length <= 15;
    }

    /// <summary>
    /// Validates Turkish TC Kimlik No (11 digits + checksum) or foreign passport (6-15 alphanumeric chars).
    /// </summary>
    public static bool IsValidIdentityOrPassport(string? value, string nationality = "T.C.")
    {
        if (string.IsNullOrWhiteSpace(value)) return false;
        var v = value.Trim().ToUpperInvariant();

        if (string.Equals(nationality, "T.C.", StringComparison.OrdinalIgnoreCase) && Regex.IsMatch(v, @"^\d+$"))
        {
            if (v.Length != 11 || v[0] == '0') return false;
            int[] d = v.Select(c => c - '0').ToArray();
            int oddSum = d[0] + d[2] + d[4] + d[6] + d[8];
            int evenSum = d[1] + d[3] + d[5] + d[7];
            int d10 = ((oddSum * 7) - evenSum) % 10;
            if (d10 < 0) d10 += 10;
            if (d[9] != d10) return false;
            int sumFirst10 = d.Take(10).Sum();
            return d[10] == (sumFirst10 % 10);
        }

        // Foreign passport format
        return Regex.IsMatch(v, @"^[A-Z0-9]{6,15}$");
    }
}

public static class FileLogger
{
    private static readonly object LockObj = new();

    public static string LogFilePath
    {
        get
        {
            var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Logs");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, $"otel_{DateTime.Today:yyyyMMdd}.log");
        }
    }

    public static void Info(string message) => Write("INFO", message);
    public static void Error(string message, Exception? ex = null) =>
        Write("ERROR", ex == null ? message : $"{message} | {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}");

    private static void Write(string level, string message)
    {
        try
        {
            lock (LockObj)
            {
                File.AppendAllText(LogFilePath, $"[{DateTime.Now:dd.MM.yyyy HH:mm:ss}] [{level}] {message}{Environment.NewLine}");
            }
        }
        catch
        {
            // Logging must never crash the app
        }
    }
}
