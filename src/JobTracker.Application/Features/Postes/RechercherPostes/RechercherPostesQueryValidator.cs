using FluentValidation;
using JobTracker.Domain.Referentiels;

namespace JobTracker.Application.Features.Postes.RechercherPostes;

/// <summary>Valide la requête <see cref="RechercherPostesQuery"/>.</summary>
public sealed class RechercherPostesQueryValidator : AbstractValidator<RechercherPostesQuery>
{
    /// <summary>Longueur maximale des mots-clés.</summary>
    public const int LongueurMax = 100;

    /// <summary>Déclare les règles de validation.</summary>
    public RechercherPostesQueryValidator()
    {
        RuleFor(x => x.Province)
            .Must(p => string.IsNullOrWhiteSpace(p) || ProvincesCanada.Trouver(p) is not null)
            .WithMessage("Province inconnue.");
        RuleFor(x => x.CodeCnp)
            .Must(c => string.IsNullOrWhiteSpace(c) || CodesCnp.Trouver(c) is not null)
            .WithMessage("Code CNP inconnu : choisissez un métier dans la liste.");
        RuleFor(x => x.MotsCles)
            .MaximumLength(LongueurMax).WithMessage($"Les mots-clés ne doivent pas dépasser {LongueurMax} caractères.");
        RuleFor(x => x.MotsCles)
            .Must((requete, motsCles) => !string.IsNullOrWhiteSpace(requete.CodeCnp) || !string.IsNullOrWhiteSpace(motsCles))
            .WithMessage("Choisissez un métier ou saisissez des mots-clés.");
    }
}
