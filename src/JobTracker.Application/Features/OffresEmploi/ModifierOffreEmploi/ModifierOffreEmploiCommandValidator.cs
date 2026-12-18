using FluentValidation;

namespace JobTracker.Application.Features.OffresEmploi.ModifierOffreEmploi;

/// <summary>
/// Valide la commande <see cref="ModifierOffreEmploiCommand"/> (règles communes de <see cref="DonneesOffreEmploiValidator"/>).
/// </summary>
public sealed class ModifierOffreEmploiCommandValidator : AbstractValidator<ModifierOffreEmploiCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public ModifierOffreEmploiCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("L'identifiant de l'offre est obligatoire.");

        Include(new DonneesOffreEmploiValidator());
    }
}
