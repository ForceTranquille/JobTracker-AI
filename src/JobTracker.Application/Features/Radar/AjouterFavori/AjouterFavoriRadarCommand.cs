using FluentValidation;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Radar.AjouterFavori;

/// <summary>
/// Commande qui garde une entreprise sous le radar. Si elle y est déjà (même nom normalisé), son identifiant est
/// retourné et rien n'est créé.
/// </summary>
/// <param name="Nom">Nom de l'entreprise.</param>
/// <param name="Ville">Ville où elle a été repérée.</param>
/// <param name="Secteur">Secteur ou mots-clés de la recherche.</param>
/// <param name="OffresActives">Nombre d'offres actives au moment de l'ajout, s'il est connu.</param>
/// <param name="Criteres">Clé des critères de la recherche qui a donné ce nombre (voir RechercheRadarDto).</param>
public sealed record AjouterFavoriRadarCommand(
    string Nom,
    string? Ville,
    string? Secteur,
    int? OffresActives,
    string? Criteres = null) : IRequest<Guid>;

/// <summary>Valide la commande <see cref="AjouterFavoriRadarCommand"/>.</summary>
public sealed class AjouterFavoriRadarCommandValidator : AbstractValidator<AjouterFavoriRadarCommand>
{
    /// <summary>Déclare les règles de validation.</summary>
    public AjouterFavoriRadarCommandValidator()
    {
        RuleFor(x => x.Nom)
            .NotEmpty().WithMessage("Le nom de l'entreprise est obligatoire.")
            .MaximumLength(EntrepriseRadar.LongueurMaxNom)
            .WithMessage($"Le nom de l'entreprise ne doit pas dépasser {EntrepriseRadar.LongueurMaxNom} caractères.");
        RuleFor(x => x.Ville).MaximumLength(EntrepriseRadar.LongueurMaxCourt)
            .WithMessage($"La ville ne doit pas dépasser {EntrepriseRadar.LongueurMaxCourt} caractères.");
        RuleFor(x => x.Secteur).MaximumLength(EntrepriseRadar.LongueurMaxCourt)
            .WithMessage($"Le secteur ne doit pas dépasser {EntrepriseRadar.LongueurMaxCourt} caractères.");
        RuleFor(x => x.OffresActives).GreaterThanOrEqualTo(0).When(x => x.OffresActives.HasValue)
            .WithMessage("Le nombre d'offres ne peut pas être négatif.");
        RuleFor(x => x.Criteres).MaximumLength(EntrepriseRadar.LongueurMaxCriteres)
            .WithMessage("Les critères de recherche sont trop longs.");
    }
}

/// <summary>Garde une entreprise sous le radar (sans doublon : même nom normalisé).</summary>
public sealed class AjouterFavoriRadarCommandHandler(
    IEntrepriseRadarRepository repository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IRequestHandler<AjouterFavoriRadarCommand, Guid>
{
    /// <inheritdoc />
    public async Task<Guid> Handle(AjouterFavoriRadarCommand request, CancellationToken cancellationToken)
    {
        var nouvelle = EntrepriseRadar.Creer(request.Nom, request.Ville, request.Secteur);
        var cle = EntrepriseSuivie.Normaliser(nouvelle.Nom);
        var existante = (await repository.ListerAsync(cancellationToken))
            .FirstOrDefault(e => EntrepriseSuivie.Normaliser(e.Nom) == cle);
        if (existante is not null)
        {
            return existante.Id;
        }

        if (request.OffresActives is { } offres)
        {
            nouvelle.EnregistrerOffresActives(offres, request.Criteres, timeProvider.GetUtcNow().UtcDateTime);
        }

        await repository.AjouterAsync(nouvelle, cancellationToken);
        await unitOfWork.SauvegarderAsync(cancellationToken);
        return nouvelle.Id;
    }
}
