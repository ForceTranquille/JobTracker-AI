using FluentValidation;

namespace JobTracker.Application.Features.Candidatures.GenererLettreMotivation;

/// <summary>
/// Valide la commande <see cref="GenererLettreMotivationCommand"/>.
/// </summary>
public sealed class GenererLettreMotivationCommandValidator : AbstractValidator<GenererLettreMotivationCommand>
{
    /// <summary>Longueur maximale du ton demandé.</summary>
    public const int LongueurMaxTon = 50;

    /// <summary>Déclare les règles de validation.</summary>
    public GenererLettreMotivationCommandValidator()
    {
        RuleFor(x => x.CandidatureId)
            .NotEmpty().WithMessage("L'identifiant de la candidature est obligatoire.");

        RuleFor(x => x.Ton)
            .MaximumLength(LongueurMaxTon)
            .WithMessage($"Le ton ne doit pas dépasser {LongueurMaxTon} caractères.");
    }
}
