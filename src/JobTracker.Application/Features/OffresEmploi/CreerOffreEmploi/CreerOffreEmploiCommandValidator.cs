using FluentValidation;

namespace JobTracker.Application.Features.OffresEmploi.CreerOffreEmploi;

/// <summary>
/// Valide la commande <see cref="CreerOffreEmploiCommand"/> (règles communes de <see cref="DonneesOffreEmploiValidator"/>).
/// </summary>
public sealed class CreerOffreEmploiCommandValidator : AbstractValidator<CreerOffreEmploiCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public CreerOffreEmploiCommandValidator()
    {
        Include(new DonneesOffreEmploiValidator());
    }
}
