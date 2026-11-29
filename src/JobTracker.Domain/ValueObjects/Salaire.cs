using JobTracker.Domain.Common;

namespace JobTracker.Domain.ValueObjects;

/// <summary>
/// Fourchette salariale annoncée par une offre d'emploi.
/// </summary>
public sealed record Salaire
{
    /// <summary>Devise utilisée par défaut (dollar canadien).</summary>
    public const string DeviseParDefaut = "CAD";

    private Salaire(decimal? minimum, decimal? maximum, string devise)
    {
        Minimum = minimum;
        Maximum = maximum;
        Devise = devise;
    }

    /// <summary>Borne inférieure de la fourchette, si connue.</summary>
    public decimal? Minimum { get; }

    /// <summary>Borne supérieure de la fourchette, si connue.</summary>
    public decimal? Maximum { get; }

    /// <summary>Code ISO 4217 de la devise, en majuscules (ex. « CAD »).</summary>
    public string Devise { get; }

    /// <summary>
    /// Crée une fourchette salariale validée.
    /// </summary>
    /// <exception cref="DomainException">
    /// Si aucune borne n'est fournie, si une borne est négative, si le minimum dépasse le maximum
    /// ou si la devise n'est pas un code de trois lettres.
    /// </exception>
    public static Salaire Creer(decimal? minimum, decimal? maximum, string devise = DeviseParDefaut)
    {
        if (!minimum.HasValue && !maximum.HasValue)
        {
            throw new DomainException("Un salaire doit préciser au moins un minimum ou un maximum.");
        }

        if (minimum.HasValue)
        {
            Guard.AgainstNegative(minimum.Value, nameof(Minimum));
        }

        if (maximum.HasValue)
        {
            Guard.AgainstNegative(maximum.Value, nameof(Maximum));
        }

        if (minimum > maximum)
        {
            throw new DomainException("Le salaire minimum ne peut pas dépasser le salaire maximum.");
        }

        var deviseValide = Guard.AgainstNullOrWhiteSpace(devise, nameof(Devise)).ToUpperInvariant();
        if (deviseValide.Length != 3 || !deviseValide.All(char.IsAsciiLetterUpper))
        {
            throw new DomainException("La devise doit être un code ISO de trois lettres (ex. « CAD »).");
        }

        return new Salaire(minimum, maximum, deviseValide);
    }
}
