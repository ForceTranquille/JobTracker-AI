using FluentValidation;
using JobTracker.Application.Common.Validation;
using JobTracker.Domain.Entities;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Features.Profils.CreerOuMettreAJourProfil;

/// <summary>
/// Valide la commande <see cref="CreerOuMettreAJourProfilCommand"/>.
/// </summary>
public sealed class CreerOuMettreAJourProfilCommandValidator : AbstractValidator<CreerOuMettreAJourProfilCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public CreerOuMettreAJourProfilCommandValidator()
    {
        RuleFor(x => x.NomComplet)
            .NotEmpty().WithMessage("Le nom complet est obligatoire.")
            .MaximumLength(Profil.LongueurMaxTexteCourt)
            .WithMessage($"Le nom complet ne doit pas dépasser {Profil.LongueurMaxTexteCourt} caractères.");

        RuleFor(x => x.Titre)
            .NotEmpty().WithMessage("Le titre professionnel est obligatoire.")
            .MaximumLength(Profil.LongueurMaxTexteCourt)
            .WithMessage($"Le titre professionnel ne doit pas dépasser {Profil.LongueurMaxTexteCourt} caractères.");

        RuleFor(x => x.ResumeCv)
            .NotEmpty().WithMessage("Le texte du CV est obligatoire.")
            .MaximumLength(ReglesCommunes.LongueurMaxTexteLong)
            .WithMessage($"Le texte du CV ne doit pas dépasser {ReglesCommunes.LongueurMaxTexteLong} caractères.");

        RuleFor(x => x.AnneesExperience)
            .GreaterThanOrEqualTo(0).WithMessage("Le nombre d'années d'expérience ne peut pas être négatif.");

        RuleForEach(x => x.Competences!)
            .ChildRules(competence =>
            {
                competence.RuleFor(c => c.Nom)
                    .NotEmpty().WithMessage("Le nom de la compétence est obligatoire.")
                    .MaximumLength(Competence.LongueurMaxNom)
                    .WithMessage($"Le nom de la compétence ne doit pas dépasser {Competence.LongueurMaxNom} caractères.");

                competence.RuleFor(c => c.AnneesExperience)
                    .GreaterThanOrEqualTo(0)
                    .WithMessage("Le nombre d'années d'expérience d'une compétence ne peut pas être négatif.");
            });

        RuleFor(x => x.Competences)
            .Must(competences => ReglesCommunes.NomsUniques(competences?.Select(c => c.Nom)))
            .WithMessage("Chaque compétence ne doit apparaître qu'une seule fois.");
    }
}
