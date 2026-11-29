using FluentValidation;

namespace JobTracker.Application.Features.Candidatures.CalculerScore;

/// <summary>
/// Valide la commande <see cref="CalculerScoreCandidatureCommand"/>.
/// </summary>
public sealed class CalculerScoreCandidatureCommandValidator : AbstractValidator<CalculerScoreCandidatureCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public CalculerScoreCandidatureCommandValidator()
    {
        RuleFor(x => x.CandidatureId)
            .NotEmpty().WithMessage("L'identifiant de la candidature est obligatoire.");
    }
}
