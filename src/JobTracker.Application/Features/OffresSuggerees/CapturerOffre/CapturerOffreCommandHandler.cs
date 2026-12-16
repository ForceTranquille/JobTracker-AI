using JobTracker.Application.Abstractions.Ia;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Competences;
using JobTracker.Application.Common.Texte;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Services;
using JobTracker.Domain.ValueObjects;
using MediatR;
using Microsoft.Extensions.Logging;

namespace JobTracker.Application.Features.OffresSuggerees.CapturerOffre;

/// <summary>
/// Enregistre une offre capturée depuis le navigateur comme offre suggérée de source
/// <see cref="Source"/>, l'analyse avec l'IA et calcule son score par rapport au profil.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>L'identifiant externe est l'empreinte de l'adresse canonique (<see cref="UrlOffre"/>) : capturer deux fois
/// la même annonce renvoie l'offre existante, sans rien modifier. Une offre d'une autre source (ou capturée sur
/// un autre site) avec le même employeur, le même intitulé et la même ville (<see cref="SignatureOffre"/>) est
/// aussi renvoyée telle quelle, avec sa source dans l'avertissement.</item>
/// <item>Si l'IA est indisponible ou si le profil n'existe pas, l'offre est tout de même enregistrée, sans score,
/// et la raison est renvoyée dans <see cref="CaptureOffreResultatDto.Avertissement"/>.</item>
/// <item>Aucune alerte n'est envoyée : l'utilisateur a l'offre sous les yeux.</item>
/// </list>
/// </remarks>
public sealed class CapturerOffreCommandHandler(
    IOffreSuggereeRepository offreSuggereeRepository,
    IProfilRepository profilRepository,
    IServiceIa serviceIa,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<CapturerOffreCommandHandler> logger) : IRequestHandler<CapturerOffreCommand, CaptureOffreResultatDto>
{
    /// <summary>Source enregistrée sur les offres capturées.</summary>
    public const string Source = "Extension";

    /// <summary>Nom utilisé quand la page ne donne pas l'employeur.</summary>
    public const string NomEntrepriseInconnue = "Entreprise non précisée";

    /// <summary>Longueur maximale du texte envoyé au service d'IA.</summary>
    public const int LongueurMaxTexteAnalyse = 20_000;

    /// <inheritdoc />
    public async Task<CaptureOffreResultatDto> Handle(CapturerOffreCommand request, CancellationToken cancellationToken)
    {
        var url = UrlOffre.Normaliser(request.Url);
        var idExterne = UrlOffre.Empreinte(url);

        var existante = await offreSuggereeRepository.ObtenirParSourceAsync(Source, idExterne, cancellationToken);
        if (existante is not null)
        {
            return new CaptureOffreResultatDto(OffreSuggereeDto.FromEntity(existante), DejaCapturee: true);
        }

        var titre = request.Titre.Trim();
        var description = request.Description?.Trim() ?? string.Empty;
        var lieu = request.Lieu?.Trim();
        var maintenantUtc = timeProvider.GetUtcNow().UtcDateTime;

        // Même annonce déjà reçue d'une source (ou capturée sur un autre site) : employeur, intitulé et ville.
        var registre = RegistreDoublons.Construire(
            await offreSuggereeRepository.ListerAsync(null, null, cancellationToken),
            maintenantUtc);
        var jumelle = registre.TrouverOffre(SignatureOffre.Calculer(titre, request.NomEntreprise, lieu));
        if (jumelle is not null)
        {
            return new CaptureOffreResultatDto(
                OffreSuggereeDto.FromEntity(jumelle),
                DejaCapturee: true,
                $"La même offre est déjà dans JobTracker (source : {jumelle.Source}).");
        }

        var offre = OffreSuggeree.Creer(
            Source,
            idExterne,
            Troncature.Tronquer(titre, OffreSuggeree.LongueurMaxTitre),
            Troncature.Tronquer(
                string.IsNullOrWhiteSpace(request.NomEntreprise) ? NomEntrepriseInconnue : request.NomEntreprise.Trim(),
                OffreSuggeree.LongueurMaxNomEntreprise),
            url,
            Troncature.Tronquer(description, OffreSuggeree.LongueurMaxExtrait),
            maintenantUtc,
            Troncature.Tronquer(lieu, OffreSuggeree.LongueurMaxLieu),
            request.DatePublication,
            CreerSalaire(request.SalaireMin, request.SalaireMax),
            modeTravail: DetecteurModeTravail.Detecter(titre, lieu, description));

        var avertissement = await AnalyserAsync(offre, description, maintenantUtc, cancellationToken);

        await offreSuggereeRepository.AjouterAsync(offre, cancellationToken);
        await unitOfWork.SauvegarderAsync(cancellationToken);

        logger.LogInformation(
            "Offre capturée depuis le navigateur : « {Titre} » ({Entreprise}), score {Score}.",
            offre.Titre, offre.NomEntreprise, offre.Score?.Valeur);

        return new CaptureOffreResultatDto(OffreSuggereeDto.FromEntity(offre), DejaCapturee: false, avertissement);
    }

    /// <summary>Extrait les compétences et calcule le score ; retourne la raison d'un score manquant.</summary>
    private async Task<string?> AnalyserAsync(
        OffreSuggeree offre,
        string description,
        DateTime maintenantUtc,
        CancellationToken cancellationToken)
    {
        try
        {
            var extraites = await serviceIa.ExtraireCompetencesAsync(
                Troncature.Tronquer($"{offre.Titre}\n{description}", LongueurMaxTexteAnalyse),
                cancellationToken);
            offre.DefinirCompetences(ConversionCompetencesExtraites.Convertir(extraites));
        }
        catch (ServiceIaIndisponibleException ex)
        {
            logger.LogWarning("Analyse IA de l'offre capturée impossible : {Message}", ex.Message);
            return "L'analyse IA n'a pas répondu : l'offre est enregistrée sans score.";
        }

        if (offre.Competences.Count == 0)
        {
            return "Aucune compétence trouvée dans l'annonce : pas de score.";
        }

        var profil = await profilRepository.ObtenirAsync(cancellationToken);
        if (profil is null)
        {
            return "Votre profil n'est pas rempli : pas de score.";
        }

        var resultat = CalculateurCorrespondance.Calculer(profil, offre.Competences);
        offre.EnregistrerScore(ScoreCorrespondance.Creer(
            resultat.Valeur,
            resultat.PointsForts,
            resultat.Manques,
            maintenantUtc));
        return null;
    }

    /// <summary>Salaire si la fourchette est cohérente, sinon <c>null</c>.</summary>
    private static Salaire? CreerSalaire(decimal? minimum, decimal? maximum)
    {
        if (minimum is null && maximum is null)
        {
            return null;
        }

        try
        {
            return Salaire.Creer(minimum, maximum);
        }
        catch (DomainException)
        {
            return null;
        }
    }
}
