using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using JobTracker.Domain.Common;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Entreprise que l'utilisateur veut suivre : ses offres sont recherchées à chaque collecte et mises en avant
/// parmi les offres suggérées.
/// </summary>
public sealed class EntrepriseSuivie : BaseEntity
{
    /// <summary>Longueur maximale du nom (identique à celle d'une entreprise).</summary>
    public const int LongueurMaxNom = Entreprise.LongueurMaxNom;

    /// <summary>Formes juridiques retirées pour comparer les noms (« CGI inc. » = « CGI »).</summary>
    private static readonly Regex _formesJuridiques = new(
        @"\b(inc|ltee|ltd|llc|corp|corporation|limitee|limited|sa|sas|sarl|gmbh|co|cie)\b\.?",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex _nonAlphanumerique = new(@"[^a-z0-9]+", RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Constructeur réservé à EF Core.</summary>
    private EntrepriseSuivie()
    {
    }

    /// <summary>Nom tel que saisi (ex. « Desjardins »).</summary>
    public string Nom { get; private set; } = null!;

    /// <summary>Crée une entreprise suivie validée.</summary>
    /// <exception cref="DomainException">Si le nom est vide, trop long ou sans lettre ni chiffre.</exception>
    public static EntrepriseSuivie Creer(string nom)
    {
        var valeur = Guard.AgainstNullOrWhiteSpace(nom, nameof(Nom), LongueurMaxNom);
        if (Normaliser(valeur).Length == 0)
        {
            throw new DomainException("Le nom de l'entreprise doit contenir au moins une lettre ou un chiffre.");
        }

        return new EntrepriseSuivie { Nom = valeur };
    }

    /// <summary>
    /// Indique si le nom d'employeur d'une offre désigne cette entreprise : noms normalisés égaux, ou l'un
    /// contenant l'autre comme mot entier (« Banque Nationale du Canada » correspond à « Banque Nationale »).
    /// </summary>
    public bool Correspond(string? nomEntreprise)
    {
        var suivi = Normaliser(Nom);
        var autre = Normaliser(nomEntreprise);
        if (suivi.Length == 0 || autre.Length == 0)
        {
            return false;
        }

        return autre == suivi
            || $" {autre} ".Contains($" {suivi} ", StringComparison.Ordinal)
            || $" {suivi} ".Contains($" {autre} ", StringComparison.Ordinal);
    }

    /// <summary>Minuscules, sans accents ni ponctuation ni forme juridique, mots séparés par une espace.</summary>
    public static string Normaliser(string? nom)
    {
        if (string.IsNullOrWhiteSpace(nom))
        {
            return string.Empty;
        }

        var decompose = nom.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sansAccents = new StringBuilder(decompose.Length);
        foreach (var caractere in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
            {
                sansAccents.Append(caractere);
            }
        }

        var texte = _nonAlphanumerique.Replace(sansAccents.ToString(), " ");
        texte = _formesJuridiques.Replace(texte, " ");
        return string.Join(' ', texte.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
