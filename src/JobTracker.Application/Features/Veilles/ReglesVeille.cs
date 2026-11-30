using FluentValidation;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Referentiels;

namespace JobTracker.Application.Features.Veilles;

/// <summary>Règles de validation communes à la création et à la modification d'une veille.</summary>
internal static class ReglesVeille
{
    /// <summary>Déclare les règles du nom, des mots-clés, du pays et des villes.</summary>
    public static void Appliquer<T>(
        AbstractValidator<T> validateur,
        System.Linq.Expressions.Expression<Func<T, string>> nom,
        System.Linq.Expressions.Expression<Func<T, string>> motsCles,
        System.Linq.Expressions.Expression<Func<T, string?>> pays,
        System.Linq.Expressions.Expression<Func<T, IReadOnlyList<string>?>> lieux)
    {
        validateur.RuleFor(nom)
            .NotEmpty().WithMessage("Le nom de la veille est obligatoire.")
            .MaximumLength(Veille.LongueurMaxNom)
            .WithMessage($"Le nom de la veille ne doit pas dépasser {Veille.LongueurMaxNom} caractères.");

        validateur.RuleFor(motsCles)
            .NotEmpty().WithMessage("Les mots-clés sont obligatoires.")
            .MaximumLength(Veille.LongueurMaxMotsCles)
            .WithMessage($"Les mots-clés ne doivent pas dépasser {Veille.LongueurMaxMotsCles} caractères.");

        validateur.RuleFor(pays)
            .Must(p => string.IsNullOrWhiteSpace(p) || PaysRecherche.EstConnu(p))
            .WithMessage("Ce pays n'est pas pris en charge par les veilles.");

        validateur.RuleFor(lieux)
            .Must(l => l is null || l.Count(v => !string.IsNullOrWhiteSpace(v)) <= Veille.NombreMaxLieux)
            .WithMessage($"Une veille ne peut pas compter plus de {Veille.NombreMaxLieux} villes.")
            .Must(l => l is null || l.All(v => v is null || v.Trim().Length <= Veille.LongueurMaxLieu))
            .WithMessage($"Une ville ne doit pas dépasser {Veille.LongueurMaxLieu} caractères.");
    }
}
