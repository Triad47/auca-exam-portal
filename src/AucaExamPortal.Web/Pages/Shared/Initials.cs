namespace AucaExamPortal.Web.Pages.Shared;

public static class Initials
{
    // Up to two letters from the first words of a name, for avatars: "Grace Uwase" becomes "GU".
    public static string For(string? name) =>
        string.Concat((name ?? string.Empty).Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(p => char.ToUpperInvariant(p[0])));
}
