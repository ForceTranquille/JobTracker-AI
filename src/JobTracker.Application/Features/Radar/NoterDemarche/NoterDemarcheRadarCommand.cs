using FluentValidation;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using MediatR;

namespace JobTracker.Application.Features.Radar.NoterDemarche;

/// <summary>Commande qui note une étape dans la chronologie d'une entreprise sous le radar.</summary>
/// <param name="FavoriId">Entreprise sous le radar.</param>
/// <param name="Etape">Nature de l'étape (CV envoyé, entretien, note…).</param>
/// <param name="Description">Détail facultatif ; obligatoire pour une note.</param>
/// <param name="SurvenuLeUtc">Date de l'étape ; maintenant si absente.</param>
public sealed record NoterDemarcheRadarCommand(Guid FavoriId, EtapeRadar Etape, string? Description, DateTime? SurvenuLeUtc = null)
    : IRequest<EntrepriseRadarDto>;

/// <summary>Valide la commande <see cref="NoterDemarcheRadarCommand"/>.</summary>
public sealed class NoterDemarcheRadarCommandValidator : AbstractValidator<NoterDemarcheRadarCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public NoterDemarcheRadarCommandValidator()
    {
        RuleFor(x => x.Etape)
            .IsInEnum().WithMessage("Étape inconnue.")
            .NotEqual(EtapeRadar.ChangementStatut).WithMessage("Les changements de statut sont ajoutés automatiquement.");
        RuleFor(x => x.Description)
            .NotEmpty().When(x => x.Etape == EtapeRadar.Note).WithMessage("Décrivez la démarche.");
        RuleFor(x => x.Description)
            .MaximumLength(EvenementRadar.LongueurMaxDescription)
            .WithMessage($"Le détail ne doit pas dépasser {EvenementRadar.LongueurMaxDescription} caractères.");
    }
}

/// <summary>Note une étape dans la chronologie ; le statut suit si l'étape fait avancer la démarche.</summary>
/// <exception cref="NotFoundException">Si le favori n'existe pas.</exception>
public sealed class NoterDemarcheRadarCommandHandler(
    IEntrepriseRadarRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<NoterDemarcheRadarCommand, EntrepriseRadarDto>
{
    /// <inheritdoc />
    public async Task<EntrepriseRadarDto> Handle(NoterDemarcheRadarCommand request, CancellationToken cancellationToken)
    {
        var favori = await repository.ObtenirParIdAsync(request.FavoriId, cancellationToken)
            ?? throw new NotFoundException(nameof(EntrepriseRadar), request.FavoriId);

        var maintenant = timeProvider.GetUtcNow().UtcDateTime;
        var date = request.SurvenuLeUtc is { } d ? DateTime.SpecifyKind(d.ToUniversalTime(), DateTimeKind.Utc) : maintenant;
        favori.NoterDemarche(request.Etape, request.Description, date, maintenant);
        await unitOfWork.SauvegarderAsync(cancellationToken);
        return EntrepriseRadarDto.FromEntity(favori);
    }
}

/// <summary>Commande qui retire une étape notée par erreur.</summary>
/// <param name="FavoriId">Entreprise sous le radar.</param>
/// <param name="EvenementId">Étape à retirer.</param>
public sealed record RetirerDemarcheRadarCommand(Guid FavoriId, Guid EvenementId) : IRequest;

/// <summary>Retire une étape de la chronologie (pas un changement de statut).</summary>
/// <exception cref="NotFoundException">Si le favori ou l'étape n'existe pas.</exception>
public sealed class RetirerDemarcheRadarCommandHandler(
    IEntrepriseRadarRepository repository,
    IUnitOfWork unitOfWork) : IRequestHandler<RetirerDemarcheRadarCommand>
{
    /// <inheritdoc />
    public async Task Handle(RetirerDemarcheRadarCommand request, CancellationToken cancellationToken)
    {
        var favori = await repository.ObtenirParIdAsync(request.FavoriId, cancellationToken)
            ?? throw new NotFoundException(nameof(EntrepriseRadar), request.FavoriId);

        if (!favori.RetirerDemarche(request.EvenementId))
        {
            throw new NotFoundException(nameof(EvenementRadar), request.EvenementId);
        }

        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}

/// <summary>Commande qui prévoit (ou efface) la prochaine étape d'un favori.</summary>
/// <param name="FavoriId">Entreprise sous le radar.</param>
/// <param name="Action">Ce qu'il faudra faire (« Relancer Julie ») ; vide pour effacer.</param>
/// <param name="Le">Date prévue, facultative.</param>
public sealed record PrevoirProchaineEtapeRadarCommand(Guid FavoriId, string? Action, DateOnly? Le) : IRequest;

/// <summary>Valide la commande <see cref="PrevoirProchaineEtapeRadarCommand"/>.</summary>
public sealed class PrevoirProchaineEtapeRadarCommandValidator : AbstractValidator<PrevoirProchaineEtapeRadarCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public PrevoirProchaineEtapeRadarCommandValidator()
    {
        RuleFor(x => x.Action)
            .MaximumLength(EntrepriseRadar.LongueurMaxProchaineAction)
            .WithMessage($"La prochaine étape ne doit pas dépasser {EntrepriseRadar.LongueurMaxProchaineAction} caractères.");
        RuleFor(x => x.Action)
            .NotEmpty().When(x => x.Le is not null).WithMessage("Décrivez la prochaine étape avant de lui donner une date.");
    }
}

/// <summary>Enregistre la prochaine étape prévue.</summary>
/// <exception cref="NotFoundException">Si le favori n'existe pas.</exception>
public sealed class PrevoirProchaineEtapeRadarCommandHandler(
    IEntrepriseRadarRepository repository,
    IUnitOfWork unitOfWork) : IRequestHandler<PrevoirProchaineEtapeRadarCommand>
{
    /// <inheritdoc />
    public async Task Handle(PrevoirProchaineEtapeRadarCommand request, CancellationToken cancellationToken)
    {
        var favori = await repository.ObtenirParIdAsync(request.FavoriId, cancellationToken)
            ?? throw new NotFoundException(nameof(EntrepriseRadar), request.FavoriId);

        favori.PrevoirProchaineEtape(request.Action, request.Le);
        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
