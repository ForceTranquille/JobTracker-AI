using FluentValidation;

namespace JobTracker.Application.Features.Candidatures.PlanifierRelance;

/// <summary>
/// Valide la commande <see cref="PlanifierRelanceCommand"/>.
/// La comparaison avec la date du jour est une règle du domaine (<c>DomainException</c>).
/// </summary>
public sealed class PlanifierRelanceCommandValidator : AbstractValidator<PlanifierRelanceCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public PlanifierRelanceCommandValidator()
    {
        RuleFor(x => x.CandidatureId)
            .NotEmpty().WithMessage("L'identifiant de la candidature est obligatoire.");

        RuleFor(x => x.Date)
            .NotEmpty().WithMessage("La date de relance est obligatoire.");
    }
}
