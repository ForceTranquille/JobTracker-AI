using FluentValidation;

namespace JobTracker.Application.Features.OffresSuggerees.AjouterOffreSuggeree;

/// <summary>
/// Valide la commande <see cref="AjouterOffreSuggereeCommand"/>.
/// </summary>
public sealed class AjouterOffreSuggereeCommandValidator : AbstractValidator<AjouterOffreSuggereeCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public AjouterOffreSuggereeCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("L'identifiant de l'offre suggérée est obligatoire.");
    }
}
