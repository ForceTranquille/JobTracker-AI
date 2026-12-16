using FluentValidation;
using JobTracker.Application.Common.Validation;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Features.OffresSuggerees.CapturerOffre;

/// <summary>
/// Valide la commande <see cref="CapturerOffreCommand"/>.
/// </summary>
public sealed class CapturerOffreCommandValidator : AbstractValidator<CapturerOffreCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public CapturerOffreCommandValidator()
    {
        RuleFor(x => x.Titre)
            .NotEmpty().WithMessage("Le titre de l'offre est obligatoire.")
            .MaximumLength(OffreSuggeree.LongueurMaxTitre)
            .WithMessage($"Le titre ne doit pas dépasser {OffreSuggeree.LongueurMaxTitre} caractères.");

        RuleFor(x => x.Url)
            .NotEmpty().WithMessage("L'adresse de l'offre est obligatoire.")
            .MaximumLength(OffreSuggeree.LongueurMaxUrl)
            .WithMessage($"L'adresse ne doit pas dépasser {OffreSuggeree.LongueurMaxUrl} caractères.")
            .Must(ReglesCommunes.EstUrlHttpOptionnelle)
            .WithMessage("L'adresse doit être une URL absolue en http ou https.");

        RuleFor(x => x.NomEntreprise)
            .MaximumLength(OffreSuggeree.LongueurMaxNomEntreprise)
            .WithMessage($"Le nom de l'entreprise ne doit pas dépasser {OffreSuggeree.LongueurMaxNomEntreprise} caractères.");

        RuleFor(x => x.Lieu)
            .MaximumLength(OffreSuggeree.LongueurMaxLieu)
            .WithMessage($"Le lieu ne doit pas dépasser {OffreSuggeree.LongueurMaxLieu} caractères.");

        RuleFor(x => x.Description)
            .MaximumLength(ReglesCommunes.LongueurMaxTexteLong)
            .WithMessage($"La description ne doit pas dépasser {ReglesCommunes.LongueurMaxTexteLong} caractères.");

        RuleFor(x => x.SalaireMin)
            .GreaterThanOrEqualTo(0m).WithMessage("Le salaire minimum ne peut pas être négatif.");

        RuleFor(x => x.SalaireMax)
            .GreaterThanOrEqualTo(0m).WithMessage("Le salaire maximum ne peut pas être négatif.");

        RuleFor(x => x)
            .Must(x => x.SalaireMin is null || x.SalaireMax is null || x.SalaireMin <= x.SalaireMax)
            .WithName("Salaire")
            .WithMessage("Le salaire minimum ne peut pas dépasser le salaire maximum.");
    }
}
