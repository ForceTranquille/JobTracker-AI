using FluentValidation;
using Gabarit = JobTracker.Domain.Entities.GabaritCv;

namespace JobTracker.Application.Features.GabaritCv.DefinirGabaritCv;

/// <summary>
/// Valide la commande <see cref="DefinirGabaritCvCommand"/> avant toute lecture du fichier. La structure du
/// document (archive Word, macros, taille décompressée) est ensuite vérifiée par le domaine.
/// </summary>
public sealed class DefinirGabaritCvCommandValidator : AbstractValidator<DefinirGabaritCvCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public DefinirGabaritCvCommandValidator()
    {
        RuleFor(x => x.NomFichier)
            .NotEmpty().WithMessage("Le nom du fichier est obligatoire.")
            .MaximumLength(Gabarit.LongueurMaxNomFichier)
            .WithMessage($"Le nom du fichier ne doit pas dépasser {Gabarit.LongueurMaxNomFichier} caractères.")
            .Must(nom => nom is not null && nom.Trim().EndsWith(".docx", StringComparison.OrdinalIgnoreCase))
            .WithMessage("Le gabarit doit être un document Word (.docx).");

        RuleFor(x => x.Contenu)
            .NotNull().WithMessage("Le fichier est obligatoire.")
            .Must(contenu => contenu is { Length: > 0 }).WithMessage("Le fichier est vide.")
            .Must(contenu => contenu is null || contenu.Length <= Gabarit.TailleMaxOctets)
            .WithMessage($"Le gabarit ne doit pas dépasser {Gabarit.TailleMaxOctets / (1024 * 1024)} Mo.");
    }
}
