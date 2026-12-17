using FluentValidation;
using JobTracker.Domain.Common;

namespace JobTracker.Application.Features.Diplomes.AjouterPieceDiplome;

/// <summary>
/// Valide la commande <see cref="AjouterPieceDiplomeCommand"/>. Le format réel du fichier est ensuite vérifié par
/// le domaine, d'après son contenu.
/// </summary>
public sealed class AjouterPieceDiplomeCommandValidator : AbstractValidator<AjouterPieceDiplomeCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public AjouterPieceDiplomeCommandValidator()
    {
        RuleFor(x => x.DiplomeId).NotEmpty().WithMessage("Le diplôme est obligatoire.");
        RuleFor(x => x.Type).IsInEnum().WithMessage("Choisissez le type de document.");

        RuleFor(x => x.NomFichier)
            .NotEmpty().WithMessage("Le nom du fichier est obligatoire.")
            .MaximumLength(FichierJustificatif.LongueurMaxNomFichier)
            .WithMessage($"Le nom du fichier ne doit pas dépasser {FichierJustificatif.LongueurMaxNomFichier} caractères.");

        RuleFor(x => x.Contenu)
            .NotNull().WithMessage("Le fichier est obligatoire.")
            .Must(contenu => contenu is { Length: > 0 }).WithMessage("Le fichier est vide.")
            .Must(contenu => contenu is null || contenu.Length <= FichierJustificatif.TailleMaxOctets)
            .WithMessage($"Le fichier ne doit pas dépasser {FichierJustificatif.TailleMaxOctets / (1024 * 1024)} Mo.");
    }
}
