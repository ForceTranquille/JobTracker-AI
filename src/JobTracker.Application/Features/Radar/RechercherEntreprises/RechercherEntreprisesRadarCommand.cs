using JobTracker.Application.Dtos;
using MediatR;

namespace JobTracker.Application.Features.Radar.RechercherEntreprises;

/// <summary>
/// Cherche les entreprises qui recrutent dans une région, par secteur et/ou par code CNP. C'est une commande et
/// non une requête : elle enregistre aussi le nombre d'offres observé pour chaque favori trouvé (la tendance).
/// </summary>
/// <param name="Lieu">Ville ou région (vide : tout le pays).</param>
/// <param name="Pays">Code du pays (défaut « ca »).</param>
/// <param name="Secteur">Secteur ou mots-clés libres (ex. « banque », « .NET »).</param>
/// <param name="CodeCnp">Code CNP du métier visé (ex. « 21232 »).</param>
public sealed record RechercherEntreprisesRadarCommand(
    string? Lieu,
    string? Pays,
    string? Secteur,
    string? CodeCnp) : IRequest<RechercheRadarDto>;
