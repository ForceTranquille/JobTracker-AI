using JobTracker.Domain.Common;

namespace JobTracker.Domain.ValueObjects;

/// <summary>
/// Compétence détenue par un candidat, avec son nombre d'années d'expérience.
/// </summary>
public sealed record Competence
{
    /// <summary>Longueur maximale du nom d'une compétence.</summary>
    public const int LongueurMaxNom = 100;

    private Competence(string nom, int anneesExperience)
    {
        Nom = nom;
        AnneesExperience = anneesExperience;
    }

    /// <summary>Nom de la compétence (ex. « C# »), sans espaces superflus.</summary>
    public string Nom { get; }

    /// <summary>Nombre d'années d'expérience (zéro ou plus).</summary>
    public int AnneesExperience { get; }

    /// <summary>
    /// Crée une compétence validée.
    /// </summary>
    /// <exception cref="DomainException">Si le nom est vide ou trop long, ou si les années sont négatives.</exception>
    public static Competence Creer(string nom, int anneesExperience = 0) =>
        new(
            Guard.AgainstNullOrWhiteSpace(nom, nameof(Nom), LongueurMaxNom),
            Guard.AgainstNegative(anneesExperience, nameof(AnneesExperience)));

    /// <summary>
    /// Indique si deux compétences portent le même nom, sans tenir compte de la casse.
    /// </summary>
    public bool EstEquivalente(Competence autre)
    {
        ArgumentNullException.ThrowIfNull(autre);
        return string.Equals(Nom, autre.Nom, StringComparison.OrdinalIgnoreCase);
    }
}
