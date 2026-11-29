using FluentValidation;

namespace JobTracker.Application.Features.OffresSuggerees.IgnorerOffreSuggeree;

/// <summary>
/// Valide la commande <see cref="IgnorerOffreSuggereeCommand"/>.
/// </summary>
public sealed class IgnorerOffreSuggereeCommandValidator : AbstractValidator<IgnorerOffreSuggereeCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public IgnorerOffreSuggereeCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("L'identifiant de l'offre suggérée est obligatoire.");
    }
}
