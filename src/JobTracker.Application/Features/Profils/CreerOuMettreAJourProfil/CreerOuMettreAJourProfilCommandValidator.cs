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

        When(x => x.Coordonnees is not null, () =>
        {
            RuleFor(x => x.Coordonnees!.Courriel)
                .MaximumLength(Profil.LongueurMaxCoordonnee)
                .WithMessage($"Le courriel ne doit pas dépasser {Profil.LongueurMaxCoordonnee} caractères.")
                .Must(courriel => string.IsNullOrWhiteSpace(courriel) || Profil.EstCourrielValide(courriel.Trim()))
                .WithMessage("Le courriel doit avoir la forme nom@domaine.ca.")
                .OverridePropertyName("Coordonnees.Courriel");

            RuleFor(x => x.Coordonnees!.Telephone)
                .MaximumLength(Profil.LongueurMaxTelephone)
                .WithMessage($"Le téléphone ne doit pas dépasser {Profil.LongueurMaxTelephone} caractères.")
                .OverridePropertyName("Coordonnees.Telephone");

            RuleFor(x => x.Coordonnees!.Localite)
                .MaximumLength(Profil.LongueurMaxCoordonnee)
                .WithMessage($"La localité ne doit pas dépasser {Profil.LongueurMaxCoordonnee} caractères.")
                .OverridePropertyName("Coordonnees.Localite");

            RuleFor(x => x.Coordonnees!.LinkedIn)
                .MaximumLength(Profil.LongueurMaxAdresseWeb)
                .WithMessage($"L'adresse LinkedIn ne doit pas dépasser {Profil.LongueurMaxAdresseWeb} caractères.")
                .Must(ReglesCommunes.EstUrlHttpOptionnelle)
                .WithMessage("L'adresse LinkedIn doit commencer par http:// ou https://.")
                .OverridePropertyName("Coordonnees.LinkedIn");

            RuleFor(x => x.Coordonnees!.SiteWeb)
                .MaximumLength(Profil.LongueurMaxAdresseWeb)
                .WithMessage($"L'adresse du site ne doit pas dépasser {Profil.LongueurMaxAdresseWeb} caractères.")
                .Must(ReglesCommunes.EstUrlHttpOptionnelle)
                .WithMessage("L'adresse du site doit commencer par http:// ou https://.")
                .OverridePropertyName("Coordonnees.SiteWeb");
        });
    }
}
