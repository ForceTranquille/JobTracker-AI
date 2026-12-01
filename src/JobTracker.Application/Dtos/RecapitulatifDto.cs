using JobTracker.Domain.Enums;

namespace JobTracker.Application.Dtos;

/// <summary>
/// Récapitulatif du jour : tout ce qui attend une action, du plus urgent au moins urgent.
/// </summary>
/// <param name="Jour">Date du récapitulatif.</param>
/// <param name="RelancesDues">Candidatures dont la relance planifiée est arrivée.</param>
/// <param name="EtapesRadar">Prochaines étapes prévues sur les entreprises du radar, arrivées à échéance.</param>
/// <param name="CandidaturesAEnvoyer">Candidatures préparées (brouillons) pas encore envoyées.</param>
/// <param name="OffresAPostuler">Meilleures offres suggérées sans candidature, du meilleur score au moins bon.</param>
/// <param name="NombreOffresAPostuler">Nombre total d'offres suggérées retenues (avant la limite d'affichage).</param>
/// <param name="ScoreMin">Score minimal retenu pour les offres suggérées.</param>
public sealed record RecapitulatifDto(
    DateOnly Jour,
    IReadOnlyList<CandidatureRecapDto> RelancesDues,
    IReadOnlyList<EtapeRadarRecapDto> EtapesRadar,
    IReadOnlyList<CandidatureRecapDto> CandidaturesAEnvoyer,
    IReadOnlyList<OffreRecapDto> OffresAPostuler,
    int NombreOffresAPostuler,
    int ScoreMin)
{
    /// <summary>Vrai s'il n'y a rien à faire aujourd'hui.</summary>
    public bool EstVide =>
        RelancesDues.Count == 0 && EtapesRadar.Count == 0 && CandidaturesAEnvoyer.Count == 0 && OffresAPostuler.Count == 0;
}

/// <summary>Candidature à relancer ou à envoyer.</summary>
/// <param name="Id">Identifiant de la candidature.</param>
/// <param name="Titre">Poste.</param>
/// <param name="Entreprise">Employeur.</param>
/// <param name="Url">Lien vers l'annonce, s'il est connu.</param>
/// <param name="Depuis">Date de référence : relance prévue, ou création du brouillon.</param>
/// <param name="Jours">Jours écoulés depuis <paramref name="Depuis"/> (0 = aujourd'hui).</param>
public sealed record CandidatureRecapDto(Guid Id, string Titre, string Entreprise, string? Url, DateOnly Depuis, int Jours);

/// <summary>Prochaine étape d'une entreprise du radar.</summary>
/// <param name="FavoriId">Entreprise sous le radar.</param>
/// <param name="Entreprise">Nom de l'entreprise.</param>
/// <param name="Action">Ce qui est prévu (« Relancer Julie »).</param>
/// <param name="Le">Date prévue.</param>
/// <param name="JoursDeRetard">0 si c'est aujourd'hui.</param>
public sealed record EtapeRadarRecapDto(Guid FavoriId, string Entreprise, string Action, DateOnly Le, int JoursDeRetard);

/// <summary>Offre suggérée à ne pas laisser passer.</summary>
/// <param name="Id">Identifiant de l'offre suggérée.</param>
/// <param name="Titre">Poste.</param>
/// <param name="Entreprise">Employeur.</param>
/// <param name="Lieu">Lieu, s'il est connu.</param>
/// <param name="Score">Score de correspondance.</param>
/// <param name="Url">Lien vers l'annonce.</param>
/// <param name="ModeTravail">Mode de travail déduit, s'il est connu.</param>
/// <param name="JoursEnAttente">Jours depuis que l'offre a été trouvée.</param>
public sealed record OffreRecapDto(
    Guid Id,
    string Titre,
    string Entreprise,
    string? Lieu,
    int Score,
    string Url,
    ModeTravail? ModeTravail,
    int JoursEnAttente);

/// <summary>Résultat d'un envoi du récapitulatif.</summary>
/// <param name="Envoye">Vrai si au moins un canal l'a reçu.</param>
/// <param name="Raison">Pourquoi rien n'a été envoyé (rien à faire, aucun canal), sinon <c>null</c>.</param>
/// <param name="Erreurs">Un message par canal en échec.</param>
/// <param name="Recapitulatif">Le récapitulatif construit.</param>
public sealed record EnvoiRecapitulatifDto(bool Envoye, string? Raison, IReadOnlyList<string> Erreurs, RecapitulatifDto Recapitulatif);
