using System.Text;
using System.Security.Cryptography;
using SendGrid;
using SendGrid.Helpers.Mail;
using System.Runtime.CompilerServices;

public class EmailService
{
    private readonly SendGridClient _client;

    public EmailService()
    {
        var apiKey = Environment.GetEnvironmentVariable("SENDGRID_API_KEY");
        _client = new SendGridClient(apiKey);
    }

    // verification email
    public async Task SendVerificationEmail(string toMail, string toName, string confirmUrl)
    {  
        var msg = new SendGridMessage
        {
        From = new EmailAddress("gaja@minn.lt", "BBB"),
        Subject = "E-mail verification",
        HtmlContent = $@"
        <p>Please confirm your account by following this link and log in afterwards:</p>
        <p>{confirmUrl}</p>
        <p>Link expires in 24 hours.</p>
        <p>Contact the sender if can't log in after verification</p>",
        PlainTextContent = $"Please confirm your account by clicking this link and log in afterwards: {confirmUrl}\nLink expires in 24 hours.\nContact the sender if can't log in after verification"
        };
        
        msg.AddTo(new EmailAddress(toMail, toName));
        await _client.SendEmailAsync(msg);
    }

    // reminder email
    public async Task SendReminderEmail (string toMail, string toName, List<string> gameNames)
    {
        var gameListText = string.Join("\n", gameNames);
        var gameListHtml = string.Join("", gameNames.Select(g => $"<li>{g}</li>"));

        var msg = new SendGridMessage
        {
        From = new EmailAddress("gaja@minn.lt", "BBB"),
        Subject = "Reminder to return boardgames",
        HtmlContent = $@"
        <p>We are reminding you that you have to return these games within 3 days:</p>
        <ul>{gameListHtml}</ul>",
        PlainTextContent = $"We are reminding you that you have to return these games within 3 days: {gameListText}"
        };
        
        msg.AddTo(new EmailAddress(toMail, toName));
        await _client.SendEmailAsync(msg);
    }

}

public static class EmailTokenHmac
{
    public static string GenerateToken(int userId, TimeSpan validFor, string serverSecret)
    {
        var expiry = DateTimeOffset.UtcNow.Add(validFor).ToUnixTimeSeconds(); // 24 hours
        var payload = $"{userId}|{expiry}";
        var payloadBytes = Encoding.UTF8.GetBytes(payload);

        var key = BuildKey(serverSecret);
        var signature = ComputeHmacSha256(key, payloadBytes);

        return Base64UrlEncode(payloadBytes) + "." + Base64UrlEncode(signature);
    }

    // this is on link click when verifying e-mail
    public static bool TryValidateToken(string token, string serverSecret, out int userId, out DateTimeOffset expiry)
    {
        userId = 0;
        expiry = DateTimeOffset.MinValue;
        if (string.IsNullOrEmpty(token)) return false;

        var parts = token.Split('.');
        if (parts.Length != 2) return false;

        byte[] payloadBytes, sigBytes;
        try
        {
            payloadBytes = Base64UrlDecode(parts[0]);
            sigBytes = Base64UrlDecode(parts[1]);
        }
        catch
        {
            return false;
        }

        var payload = Encoding.UTF8.GetString(payloadBytes);
        var payloadParts = payload.Split('|');
        if (payloadParts.Length != 2) return false;
        if (!int.TryParse(payloadParts[0], out userId)) return false;
        if (!long.TryParse(payloadParts[1], out var unix)) return false;

        expiry = DateTimeOffset.FromUnixTimeSeconds(unix);

        var key = BuildKey(serverSecret: serverSecret);
        var expectedSig = ComputeHmacSha256(key, payloadBytes);
        if (!FixedTimeEquals(expectedSig, sigBytes)) return false;

        if (expiry < DateTimeOffset.UtcNow) return false;

        return true;
    }

    private static byte[] BuildKey(string serverSecret)
    {
        if (string.IsNullOrEmpty(serverSecret))
        throw new ArgumentException("Server secret must be provided");

        return Encoding.UTF8.GetBytes(serverSecret);
    }

    private static byte[] ComputeHmacSha256(byte[] key, byte[] data)
    {
        using var h = new HMACSHA256(key);
        return h.ComputeHash(data);
    }

    private static bool FixedTimeEquals(byte[] a, byte[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        int diff = 0;
        for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
        return diff == 0;
    }

    private static string Base64UrlEncode(byte[] input)
    {
        var s = Convert.ToBase64String(input);
        s = s.Split('=')[0];
        s = s.Replace('+', '-');
        s = s.Replace('/', '_');
        return s;
    }

    private static byte[] Base64UrlDecode(string input)
    {
        var s = input.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4)
        {
            case 2: s += "=="; break;
            case 3: s += "="; break;
        }
        return Convert.FromBase64String(s);
    }
}