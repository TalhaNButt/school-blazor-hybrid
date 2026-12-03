using System.Net.Mail;

namespace MyHybridApp2.Infrastructure.Email;

/// <summary>"Email" configuration section. Validated at startup, so a missing setting fails fast.</summary>
internal sealed class EmailOptions
{
    public const string SectionName = "Email";

    public string FromAddress { get; set; } = string.Empty;
    public string FromName { get; set; } = "School Connect";
    public SmtpOptions Smtp { get; set; } = new();

    public IEnumerable<string> Validate()
    {
        if (!MailAddress.TryCreate(FromAddress, out _))
        {
            yield return "Email:FromAddress must be a valid email address.";
        }

        if (string.IsNullOrWhiteSpace(Smtp.Host))
        {
            yield return "Email:Smtp:Host is required.";
        }

        if (Smtp.Port is < 1 or > 65535)
        {
            yield return "Email:Smtp:Port must be between 1 and 65535.";
        }

        if (!string.IsNullOrEmpty(Smtp.Username) && string.IsNullOrEmpty(Smtp.Password))
        {
            yield return "Email:Smtp:Password is required when Email:Smtp:Username is set.";
        }
    }
}

internal sealed class SmtpOptions
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;

    /// <summary>Uses STARTTLS. Implicit TLS (usually port 465) is not supported by <see cref="SmtpClient"/>.</summary>
    public bool EnableSsl { get; set; } = true;

    public string? Username { get; set; }

    /// <summary>Secret. Set it through user secrets or an environment variable, never in appsettings.json.</summary>
    public string? Password { get; set; }

    public int TimeoutSeconds { get; set; } = 30;
}
