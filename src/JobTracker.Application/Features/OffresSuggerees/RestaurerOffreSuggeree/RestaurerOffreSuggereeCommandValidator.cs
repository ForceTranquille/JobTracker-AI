using FluentValidation;

namespace JobTracker.Application.Features.OffresSuggerees.RestaurerOffreSuggeree;

/// <summary>
/// Valide la commande <see cref="RestaurerOffreSuggereeCommand"/>.
/// </summary>
public sealed class RestaurerOffreSuggereeCommandValidator : AbstractValidator<RestaurerOffreSuggereeCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public RestaurerOffreSuggereeCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("L'identifiant de l'offre suggérée est obligatoire.");
    }
}
