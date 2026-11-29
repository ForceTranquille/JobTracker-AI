using JobTracker.Domain.Common;
using JobTracker.Domain.Enums;

namespace JobTracker.Domain.ValueObjects;

/// <summary>
/// Compétence exigée ou souhaitée par une offre d'emploi.
/// </summary>
public sealed record CompetenceRequise
{
    /// <summary>Longueur maximale du nom d'une compétence.</summary>
    public const int LongueurMaxNom = 100;

    private CompetenceRequise(string nom, ImportanceCompetence importance, int? anneesMinimum)
    {
        Nom = nom;
        Importance = importance;
        AnneesMinimum = anneesMinimum;
    }

    /// <summary>Nom de la compétence, sans espaces superflus.</summary>
    public string Nom { get; }

    /// <summary>Niveau d'exigence de la compétence.</summary>
    public ImportanceCompetence Importance { get; }

    /// <summary>Nombre minimal d'années d'expérience demandé, s'il est précisé.</summary>
    public int? AnneesMinimum { get; }

    /// <summary>
    /// Crée une compétence requise validée.
    /// </summary>
    /// <exception cref="DomainException">Si le nom est vide ou trop long, ou si les années sont négatives.</exception>
    public static CompetenceRequise Creer(
        string nom,
        ImportanceCompetence importance = ImportanceCompetence.Obligatoire,
        int? anneesMinimum = null)
    {
        var nomValide = Guard.AgainstNullOrWhiteSpace(nom, nameof(Nom), LongueurMaxNom);
        if (anneesMinimum.HasValue)
        {
            Guard.AgainstNegative(anneesMinimum.Value, nameof(AnneesMinimum));
        }

        return new CompetenceRequise(nomValide, importance, anneesMinimum);
    }

    /// <summary>
    /// Indique si cette compétence porte le nom donné, sans tenir compte de la casse.
    /// </summary>
    public bool PorteLeNom(string nom) =>
        string.Equals(Nom, nom?.Trim(), StringComparison.OrdinalIgnoreCase);
}
