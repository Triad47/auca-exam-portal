namespace AucaExamPortal.Infrastructure.Email;

public sealed class EmailOptions
{
    public const string SectionName = "Email";

    // Leave Host empty to write emails to the log instead of sending them. This is the default for development.
    public string? Host { get; set; }

    public int Port { get; set; } = 587;

    public bool EnableSsl { get; set; } = true;

    public string? UserName { get; set; }

    public string? Password { get; set; }

    public string From { get; set; } = "exams@auca.ac.rw";
}
