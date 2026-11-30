using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using JobTracker.Domain.Enums;

namespace JobTracker.Domain.Services;

/// <summary>
/// Déduit le mode de travail (hybride, télétravail, présentiel) du titre, du lieu et de l'extrait d'une offre,
/// en français et en anglais. Retourne <c>null</c> quand l'offre ne le précise pas.
/// </summary>
/// <remarks>
/// L'hybride est testé en premier : une offre hybride parle presque toujours aussi de télétravail. Les mentions
/// négatives (« pas de télétravail », « no remote ») comptent comme du présentiel.
/// </remarks>
public static class DetecteurModeTravail
{
    private static readonly Regex _hybride = Creer(
        @"\bhybrid(e|es)?\b|mode hybride|teletravail partiel|partiellement en teletravail"
        + @"|\d\s*(jours?|days?)\s*(par|a la|per|/)\s*(semaine|week)\s*(au bureau|en presentiel|on[- ]?site|in[- ]?office)"
        + @"|(au bureau|en presentiel|on[- ]?site|in[- ]?office)\s*\d\s*(jours?|days?)");

    private static readonly Regex _presentielNegatif = Creer(
        @"\b(pas|aucun|sans) (de )?teletravail\b|\bno remote\b|\bnot remote\b|\bremote (work )?(is )?not (possible|available)\b");

    private static readonly Regex _teletravail = Creer(
        @"\bteletravail\b|\bremote\b|a distance|\bwork from home\b|\bwfh\b|\bdistanciel\b|\b100 ?% virtuel\b|\bfully remote\b");

    private static readonly Regex _presentiel = Creer(
        @"\bpresentiel\b|\bsur place\b|\bon[- ]?site\b|\bin[- ]?office\b|\bau bureau\b|\bin[- ]?person\b");

    /// <summary>Mode de travail mentionné par l'offre, ou <c>null</c>.</summary>
    public static ModeTravail? Detecter(string? titre, string? lieu, string? extrait)
    {
        var texte = Preparer($"{titre}\n{lieu}\n{extrait}");
        if (texte.Length == 0)
        {
            return null;
        }

        if (_hybride.IsMatch(texte))
        {
            return ModeTravail.Hybride;
        }

        if (_presentielNegatif.IsMatch(texte))
        {
            return ModeTravail.Presentiel;
        }

        if (_teletravail.IsMatch(texte))
        {
            return ModeTravail.Teletravail;
        }

        return _presentiel.IsMatch(texte) ? ModeTravail.Presentiel : null;
    }

    /// <summary>Minuscules, sans accents, tirets et barres conservés.</summary>
    private static string Preparer(string texte)
    {
        var decompose = texte.ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var resultat = new StringBuilder(decompose.Length);
        foreach (var caractere in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
            {
                resultat.Append(caractere);
            }
        }

        return resultat.ToString().Trim();
    }

    private static Regex Creer(string motif) =>
        new(motif, RegexOptions.CultureInvariant | RegexOptions.Compiled);
}
