using FluentValidation;
using JobTracker.Application.Common.Validation;
using JobTracker.Domain.Entities;
using JobTracker.Domain.ValueObjects;

namespace JobTracker.Application.Features.OffresEmploi;

/// <summary>
/// Règles communes aux champs d'une offre, incluses par les validateurs de création et de modification.
/// </summary>
public sealed class DonneesOffreEmploiValidator : AbstractValidator<IDonneesOffreEmploi>
{
    /// <summary>Déclare les règles de validation.</summary>
    public DonneesOffreEmploiValidator()
    {
        RuleFor(x => x.Titre)
            .NotEmpty().WithMessage("Le titre de l'offre est obligatoire.")
            .MaximumLength(OffreEmploi.LongueurMaxTitre)
            .WithMessage($"Le titre ne doit pas dépasser {OffreEmploi.LongueurMaxTitre} caractères.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("La description de l'offre est obligatoire.")
            .MaximumLength(ReglesCommunes.LongueurMaxTexteLong)
            .WithMessage($"La description ne doit pas dépasser {ReglesCommunes.LongueurMaxTexteLong} caractères.");

        RuleFor(x => x.EntrepriseId)
            .NotEmpty().WithMessage("L'identifiant de l'entreprise est obligatoire.");

        RuleFor(x => x.TypeEmploi)
            .IsInEnum().WithMessage("Le type d'emploi est invalide.");

        RuleFor(x => x.ModeTravail)
            .IsInEnum().WithMessage("Le mode de travail est invalide.");

        RuleFor(x => x.Url)
            .MaximumLength(OffreEmploi.LongueurMaxUrl)
            .WithMessage($"L'URL ne doit pas dépasser {OffreEmploi.LongueurMaxUrl} caractères.")
            .Must(ReglesCommunes.EstUrlHttpOptionnelle)
            .WithMessage("L'URL doit être une URL absolue en http ou https.");

        RuleFor(x => x.Localisation)
            .MaximumLength(OffreEmploi.LongueurMaxLocalisation)
            .WithMessage($"La localisation ne doit pas dépasser {OffreEmploi.LongueurMaxLocalisation} caractères.");

        When(x => x.Salaire is not null, () =>
        {
            RuleFor(x => x.Salaire!.Minimum)
                .GreaterThanOrEqualTo(0m).WithMessage("Le salaire minimum ne peut pas être négatif.");

            RuleFor(x => x.Salaire!.Maximum)
                .GreaterThanOrEqualTo(0m).WithMessage("Le salaire maximum ne peut pas être négatif.");

            RuleFor(x => x.Salaire!)
                .Must(s => s.Minimum.HasValue || s.Maximum.HasValue)
                .WithMessage("Un salaire doit préciser au moins un minimum ou un maximum.")
                .Must(s => s.Minimum is null || s.Maximum is null || s.Minimum <= s.Maximum)
                .WithMessage("Le salaire minimum ne peut pas dépasser le salaire maximum.");

            RuleFor(x => x.Salaire!.Devise)
                .NotEmpty().WithMessage("La devise est obligatoire.")
                .Length(3).WithMessage("La devise doit être un code ISO de trois lettres (ex. « CAD »).");
        });

        RuleForEach(x => x.Competences!)
            .ChildRules(competence =>
            {
                competence.RuleFor(c => c.Nom)
                    .NotEmpty().WithMessage("Le nom de la compétence est obligatoire.")
                    .MaximumLength(CompetenceRequise.LongueurMaxNom)
                    .WithMessage(
                        $"Le nom de la compétence ne doit pas dépasser {CompetenceRequise.LongueurMaxNom} caractères.");

                competence.RuleFor(c => c.Importance)
                    .IsInEnum().WithMessage("L'importance de la compétence est invalide.");

                competence.RuleFor(c => c.AnneesMinimum)
                    .GreaterThanOrEqualTo(0).WithMessage("Le nombre minimal d'années ne peut pas être négatif.");
            });

        RuleFor(x => x.Competences)
            .Must(competences => ReglesCommunes.NomsUniques(competences?.Select(c => c.Nom)))
            .WithMessage("Chaque compétence ne doit apparaître qu'une seule fois.");
    }
}
