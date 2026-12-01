using FluentValidation;
using System.Runtime.CompilerServices;
using JobTracker.Application.Abstractions.ContratsPublics;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Entities;
using MediatR;

namespace JobTracker.Application.Features.Radar.Contrats;

/// <summary>
/// Requête qui retourne les contrats publics récents (SEAO) obtenus par chaque entreprise : un contrat décroché
/// annonce souvent des embauches.
/// </summary>
/// <param name="Noms">Noms des entreprises (au plus 200).</param>
public sealed record SignalerContratsPublicsQuery(IReadOnlyList<string> Noms) : IRequest<SignalContratsDto>;

/// <summary>Valide la requête <see cref="SignalerContratsPublicsQuery"/>.</summary>
public sealed class SignalerContratsPublicsQueryValidator : AbstractValidator<SignalerContratsPublicsQuery>
{
    /// <summary>Déclare les règles de validation.</summary>
    public SignalerContratsPublicsQueryValidator()
    {
        RuleFor(x => x.Noms).NotNull().Must(n => n is null || n.Count <= CorrespondanceNoms.MaxNoms)
            .WithMessage($"Au plus {CorrespondanceNoms.MaxNoms} entreprises à la fois.");
    }
}

/// <summary>
/// Croise les noms d'entreprise avec les fournisseurs des contrats récents. Pour chaque entreprise : au plus
/// <see cref="MaxParEntreprise"/> contrats, les plus récents d'abord. Les entreprises sans contrat ne sont pas renvoyées.
/// </summary>
public sealed class SignalerContratsPublicsQueryHandler(IServiceContratsPublics service)
    : IRequestHandler<SignalerContratsPublicsQuery, SignalContratsDto>
{
    /// <summary>Contrats renvoyés au plus par entreprise.</summary>
    public const int MaxParEntreprise = 3;

    /// <summary>
    /// Index des fournisseurs par lot de contrats : construit une seule fois tant que le service garde le même lot
    /// en mémoire (la normalisation de milliers de noms ne se refait pas à chaque requête).
    /// </summary>
    private static readonly ConditionalWeakTable<ContratsPublicsRecents, IndexNoms<ContratPublic>> _index = [];

    /// <inheritdoc />
    public async Task<SignalContratsDto> Handle(SignalerContratsPublicsQuery request, CancellationToken cancellationToken)
    {
        var recents = await service.ObtenirAsync(cancellationToken);
        var index = _index.GetValue(recents, r => new IndexNoms<ContratPublic>(r.Contrats, c => EntrepriseSuivie.Normaliser(c.Fournisseur)));

        var entreprises = new List<ContratsEntrepriseDto>();
        foreach (var nom in request.Noms.Where(n => !string.IsNullOrWhiteSpace(n)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var trouves = index.Chercher(EntrepriseSuivie.Normaliser(nom))
                .OrderByDescending(c => c.Date ?? DateOnly.MinValue)
                .ThenByDescending(c => c.Montant ?? 0)
                .Take(MaxParEntreprise)
                .Select(c => new ContratPublicDto(c.Fournisseur, c.Acheteur, c.Titre, c.Montant, c.Date))
                .ToList();
            if (trouves.Count > 0)
            {
                entreprises.Add(new ContratsEntrepriseDto(nom, trouves));
            }
        }

        return new SignalContratsDto(entreprises, recents.Source, recents.Erreur, recents.Desactive);
    }
}
