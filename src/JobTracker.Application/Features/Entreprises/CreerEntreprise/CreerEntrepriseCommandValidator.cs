using FluentValidation;
using JobTracker.Application.Common.Validation;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Features.Entreprises.CreerEntreprise;

/// <summary>
/// Valide la commande <see cref="CreerEntrepriseCommand"/>.
/// </summary>
public sealed class CreerEntrepriseCommandValidator : AbstractValidator<CreerEntrepriseCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public CreerEntrepriseCommandValidator()
    {
        RuleFor(x => x.Nom)
            .NotEmpty().WithMessage("Le nom de l'entreprise est obligatoire.")
            .MaximumLength(Entreprise.LongueurMaxNom)
            .WithMessage($"Le nom de l'entreprise ne doit pas dépasser {Entreprise.LongueurMaxNom} caractères.");

        RuleFor(x => x.Ville)
            .MaximumLength(Entreprise.LongueurMaxTexteCourt)
            .WithMessage($"La ville ne doit pas dépasser {Entreprise.LongueurMaxTexteCourt} caractères.");

        RuleFor(x => x.Secteur)
            .MaximumLength(Entreprise.LongueurMaxTexteCourt)
            .WithMessage($"Le secteur ne doit pas dépasser {Entreprise.LongueurMaxTexteCourt} caractères.");

        RuleFor(x => x.SiteWeb)
            .MaximumLength(Entreprise.LongueurMaxSiteWeb)
            .WithMessage($"Le site web ne doit pas dépasser {Entreprise.LongueurMaxSiteWeb} caractères.")
            .Must(ReglesCommunes.EstUrlHttpOptionnelle)
            .WithMessage("Le site web doit être une URL absolue en http ou https.");
    }
}
