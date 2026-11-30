using FluentValidation;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Features.EntreprisesSuivies.SuivreEntreprise;

/// <summary>Valide la commande <see cref="SuivreEntrepriseCommand"/>.</summary>
public sealed class SuivreEntrepriseCommandValidator : AbstractValidator<SuivreEntrepriseCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public SuivreEntrepriseCommandValidator()
    {
        RuleFor(x => x.Nom)
            .NotEmpty().WithMessage("Le nom de l'entreprise est obligatoire.")
            .MaximumLength(EntrepriseSuivie.LongueurMaxNom)
            .WithMessage($"Le nom de l'entreprise ne doit pas dépasser {EntrepriseSuivie.LongueurMaxNom} caractères.");
    }
}
