using FluentValidation;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Common.Validation;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using MediatR;

namespace JobTracker.Application.Features.Radar.ModifierFavori;

/// <summary>
/// Commande qui met à jour la fiche d'une entreprise sous le radar : statut, page carrières, contact et notes.
/// Un champ facultatif vide est effacé.
/// </summary>
public sealed record ModifierFavoriRadarCommand(
    Guid Id,
    StatutRadar Statut,
    string? Ville,
    string? Secteur,
    string? SiteCarrieres,
    string? ContactNom,
    string? ContactPoste,
    string? ContactCourriel,
    string? ContactLinkedIn,
    string? Notes) : IRequest;

/// <summary>Valide la commande <see cref="ModifierFavoriRadarCommand"/>.</summary>
public sealed class ModifierFavoriRadarCommandValidator : AbstractValidator<ModifierFavoriRadarCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public ModifierFavoriRadarCommandValidator()
    {
        RuleFor(x => x.Statut).IsInEnum().WithMessage("Statut inconnu.");
        RuleFor(x => x.Ville).MaximumLength(EntrepriseRadar.LongueurMaxCourt)
            .WithMessage($"La ville ne doit pas dépasser {EntrepriseRadar.LongueurMaxCourt} caractères.");
        RuleFor(x => x.Secteur).MaximumLength(EntrepriseRadar.LongueurMaxCourt)
            .WithMessage($"Le secteur ne doit pas dépasser {EntrepriseRadar.LongueurMaxCourt} caractères.");
        RuleFor(x => x.SiteCarrieres)
            .MaximumLength(EntrepriseRadar.LongueurMaxUrl).WithMessage("L'adresse de la page carrières est trop longue.")
            .Must(ReglesCommunes.EstUrlHttpOptionnelle).WithMessage("La page carrières doit être une adresse web (https://…).");
        RuleFor(x => x.ContactNom).MaximumLength(EntrepriseRadar.LongueurMaxContact)
            .WithMessage($"Le nom du contact ne doit pas dépasser {EntrepriseRadar.LongueurMaxContact} caractères.");
        RuleFor(x => x.ContactPoste).MaximumLength(EntrepriseRadar.LongueurMaxContact)
            .WithMessage($"Le poste du contact ne doit pas dépasser {EntrepriseRadar.LongueurMaxContact} caractères.");
        RuleFor(x => x.ContactCourriel)
            .MaximumLength(EntrepriseRadar.LongueurMaxCourriel).WithMessage("Le courriel du contact est trop long.")
            .EmailAddress().When(x => !string.IsNullOrWhiteSpace(x.ContactCourriel))
            .WithMessage("Le courriel du contact n'est pas valide.");
        RuleFor(x => x.ContactLinkedIn)
            .MaximumLength(EntrepriseRadar.LongueurMaxUrl).WithMessage("L'adresse du profil LinkedIn est trop longue.")
            .Must(ReglesCommunes.EstUrlHttpOptionnelle).WithMessage("Le profil LinkedIn doit être une adresse web (https://…).");
        RuleFor(x => x.Notes).MaximumLength(EntrepriseRadar.LongueurMaxNotes)
            .WithMessage($"Les notes ne doivent pas dépasser {EntrepriseRadar.LongueurMaxNotes} caractères.");
    }
}

/// <summary>Met à jour la fiche d'un favori du radar.</summary>
/// <exception cref="NotFoundException">Si le favori n'existe pas.</exception>
public sealed class ModifierFavoriRadarCommandHandler(
    IEntrepriseRadarRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<ModifierFavoriRadarCommand>
{
    /// <inheritdoc />
    public async Task Handle(ModifierFavoriRadarCommand request, CancellationToken cancellationToken)
    {
        var favori = await repository.ObtenirParIdAsync(request.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(EntrepriseRadar), request.Id);

        favori.MettreAJourFiche(
            request.Ville, request.Secteur, request.SiteCarrieres, request.ContactNom, request.ContactPoste,
            request.ContactCourriel, request.ContactLinkedIn, request.Notes);
        favori.ChangerStatut(request.Statut, timeProvider.GetUtcNow().UtcDateTime);
        await unitOfWork.SauvegarderAsync(cancellationToken);
    }
}
