using FluentValidation;
using JobTracker.Domain.Common;

namespace JobTracker.Application.Features.Diplomes.LireDocumentDiplome;

/// <summary>Valide la commande <see cref="LireDocumentDiplomeCommand"/>.</summary>
public sealed class LireDocumentDiplomeCommandValidator : AbstractValidator<LireDocumentDiplomeCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public LireDocumentDiplomeCommandValidator()
    {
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
