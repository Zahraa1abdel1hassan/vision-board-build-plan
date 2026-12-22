using System.Globalization;
using System.Text;

namespace VisionBoard.Api.Services;

/// <summary>
/// Forgiving text matching. SQL Server collations do not treat Arabic letter variants as equal, so
/// "اهداف" would not find "أهداف".
/// </summary>
public static class SearchText
{
    public static bool Matches(string text, string search) =>
        Fold(text).Contains(Fold(search), StringComparison.Ordinal);

    /// <summary>Ignores case, accents, Arabic vowel marks and hamza, and unifies ة/ه and ى/ي.</summary>
    public static string Fold(string text)
    {
        var folded = new StringBuilder(text.Length);
        // Decomposition splits letters such as أ into the base letter and a mark, which is then dropped.
        foreach (var c in text.Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
            folded.Append(c switch { 'ة' => 'ه', 'ى' => 'ي', _ => char.ToLowerInvariant(c) });
        }
        return folded.ToString();
    }
}
