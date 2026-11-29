using FluentValidation;

namespace JobTracker.Application.Features.Candidatures.ListerCandidatures;

/// <summary>
/// Valide la requête <see cref="ListerCandidaturesQuery"/>.
/// </summary>
public sealed class ListerCandidaturesQueryValidator : AbstractValidator<ListerCandidaturesQuery>
{
    /// <summary>Déclare les règles de validation.</summary>
    public ListerCandidaturesQueryValidator()
    {
        RuleFor(x => x.Statut)
            .IsInEnum().WithMessage("Le statut demandé est invalide.");
    }
}
