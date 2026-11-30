using FluentValidation;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Features.OffresSuggerees.ListerOffresSuggerees;

/// <summary>
/// Valide la requête <see cref="ListerOffresSuggereesQuery"/>.
/// </summary>
public sealed class ListerOffresSuggereesQueryValidator : AbstractValidator<ListerOffresSuggereesQuery>
{
    /// <summary>Déclare les règles de validation.</summary>
    public ListerOffresSuggereesQueryValidator()
    {
        RuleFor(x => x.Statut)
            .IsInEnum().WithMessage("Le statut demandé est invalide.");

        RuleFor(x => x.ScoreMin)
            .InclusiveBetween(ScoreCorrespondance.ValeurMin, ScoreCorrespondance.ValeurMax)
            .When(x => x.ScoreMin.HasValue)
            .WithMessage(
                $"Le score minimal doit être compris entre {ScoreCorrespondance.ValeurMin} et {ScoreCorrespondance.ValeurMax}.");
    }
}
