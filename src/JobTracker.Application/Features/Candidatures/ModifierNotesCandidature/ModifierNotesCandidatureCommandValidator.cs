using FluentValidation;

namespace JobTracker.Application.Features.Candidatures.ModifierNotesCandidature;

/// <summary>
/// Valide la commande <see cref="ModifierNotesCandidatureCommand"/>.
/// </summary>
public sealed class ModifierNotesCandidatureCommandValidator : AbstractValidator<ModifierNotesCandidatureCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public ModifierNotesCandidatureCommandValidator()
    {
        RuleFor(x => x.CandidatureId)
            .NotEmpty().WithMessage("L'identifiant de la candidature est obligatoire.");
    }
}
