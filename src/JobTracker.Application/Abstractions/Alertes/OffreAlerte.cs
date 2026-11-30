using JobTracker.Domain.Enums;

namespace JobTracker.Application.Abstractions.Alertes;

/// <summary>Offre signalée dans une alerte.</summary>
/// <param name="Titre">Titre du poste.</param>
/// <param name="NomEntreprise">Employeur.</param>
/// <param name="Lieu">Lieu de travail, si la source le précise.</param>
/// <param name="Score">Score de correspondance (0 à 100).</param>
/// <param name="Url">Lien vers l'annonce.</param>
/// <param name="Source">Source de l'offre (Adzuna, Jooble…).</param>
/// <param name="NomVeille">Veille qui a trouvé l'offre, s'il y en a une.</param>
/// <param name="ModeTravail">Mode de travail déduit de l'annonce, s'il est connu.</param>
public sealed record OffreAlerte(
    string Titre,
    string NomEntreprise,
    string? Lieu,
    int Score,
    string Url,
    string Source,
    string? NomVeille = null,
    ModeTravail? ModeTravail = null);
