using FluentValidation;

namespace JobTracker.Application.Features.Veilles.ModifierVeille;

/// <summary>Valide la commande <see cref="ModifierVeilleCommand"/>.</summary>
public sealed class ModifierVeilleCommandValidator : AbstractValidator<ModifierVeilleCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public ModifierVeilleCommandValidator()
    {
        RuleFor(x => x.Id).NotEmpty().WithMessage("L'identifiant de la veille est obligatoire.");
        ReglesVeille.Appliquer(this, x => x.Nom, x => x.MotsCles, x => x.Pays, x => x.Lieux);
    }
}
