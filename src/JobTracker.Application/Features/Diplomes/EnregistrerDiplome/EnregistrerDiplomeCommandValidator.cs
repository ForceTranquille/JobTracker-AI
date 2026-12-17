using FluentValidation;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Features.Diplomes.EnregistrerDiplome;

/// <summary>Valide la commande <see cref="EnregistrerDiplomeCommand"/> avant les règles du domaine.</summary>
public sealed class EnregistrerDiplomeCommandValidator : AbstractValidator<EnregistrerDiplomeCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public EnregistrerDiplomeCommandValidator()
    {
        RuleFor(x => x.Titre)
            .NotEmpty().WithMessage("Indiquez l'intitulé du diplôme.")
            .MaximumLength(Diplome.LongueurMaxTexte)
            .WithMessage($"L'intitulé ne doit pas dépasser {Diplome.LongueurMaxTexte} caractères.");

        RuleFor(x => x.Etablissement)
            .NotEmpty().WithMessage("Indiquez l'établissement.")
            .MaximumLength(Diplome.LongueurMaxTexte)
            .WithMessage($"L'établissement ne doit pas dépasser {Diplome.LongueurMaxTexte} caractères.");

        RuleFor(x => x.Pays)
            .NotEmpty().WithMessage("Indiquez le pays d'obtention.")
            .MaximumLength(Diplome.LongueurMaxPays)
            .WithMessage($"Le pays ne doit pas dépasser {Diplome.LongueurMaxPays} caractères.");

        RuleFor(x => x.Domaine)
            .MaximumLength(Diplome.LongueurMaxTexte)
            .WithMessage($"Le domaine ne doit pas dépasser {Diplome.LongueurMaxTexte} caractères.");

        RuleFor(x => x.AnneeObtention)
            .InclusiveBetween(Diplome.AnneeMin, Diplome.AnneeMax)
            .When(x => x.AnneeObtention is not null)
            .WithMessage($"L'année doit être comprise entre {Diplome.AnneeMin} et {Diplome.AnneeMax}.");

        RuleFor(x => x.Niveau).IsInEnum().WithMessage("Choisissez le niveau du diplôme.");
        RuleFor(x => x.NiveauEquivalence).IsInEnum().WithMessage("Le niveau d'équivalence n'est pas reconnu.");
    }
}
