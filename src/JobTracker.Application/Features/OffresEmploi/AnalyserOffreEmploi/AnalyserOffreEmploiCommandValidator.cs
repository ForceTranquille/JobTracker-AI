using FluentValidation;

namespace JobTracker.Application.Features.OffresEmploi.AnalyserOffreEmploi;

/// <summary>
/// Valide la commande <see cref="AnalyserOffreEmploiCommand"/>.
/// </summary>
public sealed class AnalyserOffreEmploiCommandValidator : AbstractValidator<AnalyserOffreEmploiCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public AnalyserOffreEmploiCommandValidator()
    {
        RuleFor(x => x.OffreEmploiId)
            .NotEmpty().WithMessage("L'identifiant de l'offre d'emploi est obligatoire.");
    }
}
