using FluentValidation;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Radar.NoterDemarche;

/// <summary>Commande qui note une démarche dans la chronologie d'une entreprise sous le radar.</summary>
/// <param name="FavoriId">Entreprise sous le radar.</param>
/// <param name="Description">Ce qui a été fait (« Appel avec la recruteuse », « Courriel envoyé »).</param>
public sealed record NoterDemarcheRadarCommand(Guid FavoriId, string Description) : IRequest<EvenementRadarDto>;

/// <summary>Valide la commande <see cref="NoterDemarcheRadarCommand"/>.</summary>
public sealed class NoterDemarcheRadarCommandValidator : AbstractValidator<NoterDemarcheRadarCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public NoterDemarcheRadarCommandValidator()
    {
        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Décrivez la démarche.")
            .MaximumLength(EvenementRadar.LongueurMaxDescription)
            .WithMessage($"La démarche ne doit pas dépasser {EvenementRadar.LongueurMaxDescription} caractères.");
    }
}

/// <summary>Note une démarche dans la chronologie.</summary>
/// <exception cref="NotFoundException">Si le favori n'existe pas.</exception>
public sealed class NoterDemarcheRadarCommandHandler(
    IEntrepriseRadarRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<NoterDemarcheRadarCommand, EvenementRadarDto>
{
    /// <inheritdoc />
    public async Task<EvenementRadarDto> Handle(NoterDemarcheRadarCommand request, CancellationToken cancellationToken)
    {
        var favori = await repository.ObtenirParIdAsync(request.FavoriId, cancellationToken)
            ?? throw new NotFoundException(nameof(EntrepriseRadar), request.FavoriId);

        var evenement = favori.NoterDemarche(request.Description, timeProvider.GetUtcNow().UtcDateTime);
        await unitOfWork.SauvegarderAsync(cancellationToken);
        return new EvenementRadarDto(evenement.Id, evenement.Description, evenement.Automatique, evenement.SurvenuLeUtc);
    }
}
