using FluentValidation;

namespace JobTracker.Application.Features.Veilles.CreerVeille;

/// <summary>Valide la commande <see cref="CreerVeilleCommand"/>.</summary>
public sealed class CreerVeilleCommandValidator : AbstractValidator<CreerVeilleCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public CreerVeilleCommandValidator()
    {
        ReglesVeille.Appliquer(this, x => x.Nom, x => x.MotsCles, x => x.Pays, x => x.Lieux);
    }
}
