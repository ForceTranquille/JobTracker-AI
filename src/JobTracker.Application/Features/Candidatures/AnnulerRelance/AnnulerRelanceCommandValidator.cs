using FluentValidation;

namespace JobTracker.Application.Features.Candidatures.AnnulerRelance;

/// <summary>
/// Valide la commande <see cref="AnnulerRelanceCommand"/>.
/// </summary>
public sealed class AnnulerRelanceCommandValidator : AbstractValidator<AnnulerRelanceCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public AnnulerRelanceCommandValidator()
    {
        RuleFor(x => x.CandidatureId)
            .NotEmpty().WithMessage("L'identifiant de la candidature est obligatoire.");
    }
}
