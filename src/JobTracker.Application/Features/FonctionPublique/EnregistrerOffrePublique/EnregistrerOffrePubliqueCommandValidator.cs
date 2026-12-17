using FluentValidation;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Referentiels;

namespace JobTracker.Application.Features.FonctionPublique.EnregistrerOffrePublique;

/// <summary>Valide la commande <see cref="EnregistrerOffrePubliqueCommand"/>.</summary>
public sealed class EnregistrerOffrePubliqueCommandValidator : AbstractValidator<EnregistrerOffrePubliqueCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public EnregistrerOffrePubliqueCommandValidator()
    {
        RuleFor(x => x.Titre)
            .NotEmpty().WithMessage("Indiquez le titre de l'emploi.")
            .MaximumLength(OffreFonctionPublique.LongueurMaxTexte);
        RuleFor(x => x.Organisme)
            .NotEmpty().WithMessage("Indiquez le ministère ou l'organisme.")
            .MaximumLength(OffreFonctionPublique.LongueurMaxTexte);
        RuleFor(x => x.CodeCorps)
            .Must(code => CorpsEmploiPublics.Trouver(code) is not null)
            .WithMessage("Choisissez le corps d'emploi.");
        RuleFor(x => x.Lieu).MaximumLength(OffreFonctionPublique.LongueurMaxCourt);
        RuleFor(x => x.NumeroOffre).MaximumLength(OffreFonctionPublique.LongueurMaxCourt);
        RuleFor(x => x.Url)
            .MaximumLength(OffreFonctionPublique.LongueurMaxUrl)
            .Must(url => string.IsNullOrWhiteSpace(url)
                || (Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp)))
            .WithMessage("Collez l'adresse complète de l'offre (https://…).");
        RuleFor(x => x.Exigences).MaximumLength(OffreFonctionPublique.LongueurMaxExigences);
        RuleFor(x => x.AnneesExperienceExigees)
            .InclusiveBetween(0, 40)
            .When(x => x.AnneesExperienceExigees is not null)
            .WithMessage("Les années d'expérience doivent être comprises entre 0 et 40.");
        RuleFor(x => x.FinInscription)
            .GreaterThanOrEqualTo(x => x.DebutInscription)
            .When(x => x.DebutInscription is not null && x.FinInscription is not null)
            .WithMessage("La fin de l'inscription ne peut pas précéder son début.");
    }
}
