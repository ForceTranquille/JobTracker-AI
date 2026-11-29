using FluentValidation;

namespace JobTracker.Application.Features.Candidatures.CreerCandidature;

/// <summary>
/// Valide la commande <see cref="CreerCandidatureCommand"/>.
/// </summary>
public sealed class CreerCandidatureCommandValidator : AbstractValidator<CreerCandidatureCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public CreerCandidatureCommandValidator()
    {
        RuleFor(x => x.OffreEmploiId)
            .NotEmpty().WithMessage("L'identifiant de l'offre d'emploi est obligatoire.");
    }
}
