using FluentValidation;
using JobTracker.Domain.Referentiels;

namespace JobTracker.Application.Features.Radar.RechercherEntreprises;

/// <summary>Valide la commande <see cref="RechercherEntreprisesRadarCommand"/>.</summary>
public sealed class RechercherEntreprisesRadarCommandValidator : AbstractValidator<RechercherEntreprisesRadarCommand>
{
    /// <summary>Longueur maximale du lieu et du secteur.</summary>
    public const int LongueurMax = 100;

    /// <summary>Déclare les règles de validation.</summary>
    public RechercherEntreprisesRadarCommandValidator()
    {
        RuleFor(x => x.Lieu).MaximumLength(LongueurMax).WithMessage($"Le lieu ne doit pas dépasser {LongueurMax} caractères.");
        RuleFor(x => x.Secteur).MaximumLength(LongueurMax).WithMessage($"Le secteur ne doit pas dépasser {LongueurMax} caractères.");
        RuleFor(x => x.Pays)
            .Must(p => string.IsNullOrWhiteSpace(p) || PaysRecherche.EstConnu(p))
            .WithMessage("Pays inconnu.");
        RuleFor(x => x.CodeCnp)
            .Must(c => string.IsNullOrWhiteSpace(c) || CodesCnp.Trouver(c) is not null)
            .WithMessage("Code CNP inconnu : choisissez un métier dans la liste.");
    }
}
