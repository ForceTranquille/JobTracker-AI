using FluentValidation;

namespace JobTracker.Application.Features.Candidatures.GenererCvAdapte;

/// <summary>Valide la commande <see cref="GenererCvAdapteCommand"/>.</summary>
public sealed class GenererCvAdapteCommandValidator : AbstractValidator<GenererCvAdapteCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public GenererCvAdapteCommandValidator()
    {
        RuleFor(x => x.CandidatureId)
            .NotEmpty().WithMessage("L'identifiant de la candidature est obligatoire.");
    }
}
