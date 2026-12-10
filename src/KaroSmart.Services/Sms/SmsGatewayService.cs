using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using KaroSmart.Core.Models;
using KaroSmart.Core.Security;
using KaroSmart.Data.Repositories;

namespace KaroSmart.Services.Sms;

public sealed record SmsResult(bool Ok, string Detail);

/// <summary>
/// LAN SMS gateway client (Android "SMS Gateway" app in Local Server mode).
/// Port of service/sms/SmsGatewayClient.java: settings persist encrypted; the app never
/// stores a plaintext password. Network send only happens when configured and permitted.
/// </summary>
public sealed class SmsGatewayService
{
    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(6) };

    private readonly SettingsRepository _settings;
    private readonly AuditRepository _audit;

    public SmsGatewayService(SettingsRepository settings, AuditRepository audit)
    {
        _settings = settings;
        _audit = audit;
    }

    public string Host => _settings.GetString("sms.host") ?? "";
    public int Port => int.TryParse(_settings.GetString("sms.port"), out var p) ? p : 8080;
    public string Username => _settings.GetString("sms.user") ?? "sms";
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Host);

    public void SaveSettings(string host, int port, string username, string password)
    {
        RoleGuard.RequireAdministrator();
        _settings.Set("sms.host", host.Trim());
        _settings.Set("sms.port", port.ToString());
        _settings.Set("sms.user", username.Trim());
        if (!string.IsNullOrWhiteSpace(password))
            _settings.Set("sms.pass", CredentialCrypto.Encrypt(password));
        _audit.Log(new AuditEntry { Actor = CurrentSession.Username, Action = "SMS_SETTINGS_SAVED", Detail = host.Trim(), Category = "INTEGRATIONS" });
    }

    private string BasicAuthHeader()
    {
        var encoded = CredentialCrypto.Decrypt(_settings.GetString("sms.pass") ?? "");
        var raw = $"{Username}:{encoded}";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(raw));
    }

    private string BaseUrl => $"http://{Host}:{Port}";

    public async Task<SmsResult> TestConnectionAsync()
    {
        if (!IsConfigured) return new SmsResult(false, "Enter the phone gateway host (IP address) first.");
        try
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, $"{BaseUrl}/messages?limit=1");
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic", BasicAuthHeader());
            using var resp = await Http.SendAsync(req);
            return resp.IsSuccessStatusCode
                ? new SmsResult(true, $"Gateway reachable ({(int)resp.StatusCode}).")
                : new SmsResult(false, $"Gateway returned {(int)resp.StatusCode}. Check username/password.");
        }
        catch (Exception ex)
        {
            return new SmsResult(false, $"Connection failed: {ex.Message}");
        }
    }

    public async Task<SmsResult> SendAsync(string phoneNumber, string message)
    {
        RoleGuard.RequireDataEntry();
        if (!IsConfigured) throw new InvalidOperationException("SMS gateway is not configured.");
        if (string.IsNullOrWhiteSpace(phoneNumber) || phoneNumber.Length < 9)
            throw new InvalidOperationException("A valid phone number is required.");
        if (string.IsNullOrWhiteSpace(message)) throw new InvalidOperationException("Message text is required.");

        try
        {
            var payload = JsonSerializer.Serialize(new { phone = phoneNumber.Trim(), message });
            using var req = new HttpRequestMessage(HttpMethod.Post, $"{BaseUrl}/send")
            {
                Content = new StringContent(payload, Encoding.UTF8, "application/json")
            };
            req.Headers.Authorization = new AuthenticationHeaderValue("Basic", BasicAuthHeader());
            using var resp = await Http.SendAsync(req);
            var ok = resp.IsSuccessStatusCode;
            _audit.Log(new AuditEntry
            {
                Actor = CurrentSession.Username,
                Action = ok ? "SMS_SENT" : "SMS_FAILED",
                Detail = $"{phoneNumber} ({message.Length} chars)",
                Category = "INTEGRATIONS"
            });
            return ok
                ? new SmsResult(true, "Message queued on the phone gateway.")
                : new SmsResult(false, $"Gateway returned {(int)resp.StatusCode}.");
        }
        catch (Exception ex)
        {
            return new SmsResult(false, $"Send failed: {ex.Message}");
        }
    }
}
