using FluentValidation;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Features.Candidatures.ChangerStatutCandidature;

/// <summary>
/// Valide la commande <see cref="ChangerStatutCandidatureCommand"/>.
/// La validité de la transition elle-même est une règle du domaine (<c>DomainException</c>).
/// </summary>
public sealed class ChangerStatutCandidatureCommandValidator : AbstractValidator<ChangerStatutCandidatureCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public ChangerStatutCandidatureCommandValidator()
    {
        RuleFor(x => x.CandidatureId)
            .NotEmpty().WithMessage("L'identifiant de la candidature est obligatoire.");

        RuleFor(x => x.NouveauStatut)
            .IsInEnum().WithMessage("Le statut demandé est invalide.");

        RuleFor(x => x.Commentaire)
            .MaximumLength(EvenementCandidature.LongueurMaxCommentaire)
            .WithMessage(
                $"Le commentaire ne doit pas dépasser {EvenementCandidature.LongueurMaxCommentaire} caractères.");
    }
}
