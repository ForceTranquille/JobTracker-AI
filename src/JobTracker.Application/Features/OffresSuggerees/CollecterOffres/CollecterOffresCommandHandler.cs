using JobTracker.Application.Abstractions.Ia;
using JobTracker.Application.Abstractions.Offres;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Competences;
using JobTracker.Application.Common.Options;
using JobTracker.Application.Common.Texte;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Services;
using JobTracker.Domain.ValueObjects;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobTracker.Application.Features.OffresSuggerees.CollecterOffres;

/// <summary>
/// Collecte les offres auprès de <see cref="IFournisseurOffres"/>, les déduplique, les analyse et les enregistre.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Une recherche en échec (<see cref="FournisseurOffresIndisponibleException"/>) est journalisée et signalée
/// dans <see cref="CollecteResultatDto.Erreurs"/> ; les autres recherches continuent.</item>
/// <item>Doublons écartés : même identifiant externe dans la collecte en cours, ou déjà enregistré pour la source.</item>
/// <item>Au plus <see cref="OptionsCollecte.MaxAnalysesIaParCollecte"/> nouvelles offres sont analysées par l'IA
/// (titre + extrait). Si l'IA est indisponible, l'offre est enregistrée sans compétences ni score, et les
/// analyses suivantes ne sont pas tentées.</item>
/// <item>Le score est calculé par <see cref="CalculateurCorrespondance"/> quand un profil existe et que des
/// compétences ont été extraites.</item>
/// <item>Une seule collecte s'exécute à la fois (collecte quotidienne et « Actualiser » simultanés) : la seconde
/// attend la fin de la première, puis ne trouve que des doublons.</item>
/// </list>
/// </remarks>
public sealed class CollecterOffresCommandHandler(
    IFournisseurOffres fournisseur,
    IOffreSuggereeRepository offreSuggereeRepository,
    IProfilRepository profilRepository,
    IServiceIa serviceIa,
    IUnitOfWork unitOfWork,
    IOptions<OptionsCollecte> options,
    TimeProvider timeProvider,
    ILogger<CollecterOffresCommandHandler> logger) : IRequestHandler<CollecterOffresCommand, CollecteResultatDto>
{
    /// <summary>Nombre maximal d'offres demandées par recherche, quelle que soit la configuration.</summary>
    public const int NombreMaxParRechercheAbsolu = 50;

    /// <summary>Longueur maximale du texte envoyé au service d'IA.</summary>
    public const int LongueurMaxTexteAnalyse = 20_000;

    /// <summary>Nom utilisé quand la source ne précise pas l'employeur.</summary>
    public const string NomEntrepriseInconnue = "Entreprise non précisée";

    private static readonly SemaphoreSlim _verrou = new(1, 1);

    /// <inheritdoc />
    public async Task<CollecteResultatDto> Handle(CollecterOffresCommand request, CancellationToken cancellationToken)
    {
        await _verrou.WaitAsync(cancellationToken);
        try
        {
            return await CollecterAsync(cancellationToken);
        }
        finally
        {
            _verrou.Release();
        }
    }

    private async Task<CollecteResultatDto> CollecterAsync(CancellationToken cancellationToken)
    {
        var configuration = options.Value;
        var erreurs = new List<string>();
        var recherches = 0;
        var trouvees = 0;

        // 1. Recherches (mots-clés × lieux), doublons de la collecte en cours écartés.
        var vues = new HashSet<string>(StringComparer.Ordinal);
        var candidates = new List<OffreExterne>();
        foreach (var motsCles in configuration.ObtenirMotsCles())
        {
            foreach (var lieu in configuration.ObtenirLieux())
            {
                recherches++;
                var critere = new CritereRecherche(
                    motsCles,
                    lieu,
                    Math.Max(1, configuration.JoursMax),
                    Math.Clamp(configuration.NombreMaxParRecherche, 1, NombreMaxParRechercheAbsolu));

                IReadOnlyList<OffreExterne> resultats;
                try
                {
                    resultats = await fournisseur.RechercherAsync(critere, cancellationToken);
                }
                catch (FournisseurOffresIndisponibleException ex)
                {
                    logger.LogWarning(
                        "Recherche d'offres « {MotsCles} » à {Lieu} en échec ({Fournisseur}) : {Message}",
                        motsCles, lieu, fournisseur.Nom, ex.Message);
                    erreurs.Add($"Recherche « {motsCles} » à {lieu} : {ex.Message}");
                    continue;
                }

                trouvees += resultats.Count;
                foreach (var resultat in resultats)
                {
                    if (resultat is not null
                        && !string.IsNullOrWhiteSpace(resultat.IdExterne)
                        && vues.Add(resultat.IdExterne.Trim()))
                    {
                        candidates.Add(resultat);
                    }
                }
            }
        }

        // 2. Offres déjà enregistrées pour cette source écartées.
        var nouvelles = new List<OffreExterne>();
        foreach (var candidate in candidates)
        {
            if (!await offreSuggereeRepository.ExisteAsync(fournisseur.Nom, candidate.IdExterne.Trim(), cancellationToken))
            {
                nouvelles.Add(candidate);
            }
        }

        // 3. Création, analyse et score.
        var maintenantUtc = timeProvider.GetUtcNow().UtcDateTime;
        var profil = await profilRepository.ObtenirAsync(cancellationToken);
        var analysesRestantes = Math.Max(0, configuration.MaxAnalysesIaParCollecte);
        var iaDisponible = true;
        var enregistrees = 0;
        var analysees = 0;

        foreach (var externe in nouvelles)
        {
            var offre = CreerSuggestion(externe, maintenantUtc);
            if (offre is null)
            {
                continue;
            }

            if (iaDisponible && analysesRestantes > 0)
            {
                analysesRestantes--;
                try
                {
                    var extraites = await serviceIa.ExtraireCompetencesAsync(
                        Troncature.Tronquer($"{offre.Titre}\n{offre.Extrait}", LongueurMaxTexteAnalyse),
                        cancellationToken);
                    offre.DefinirCompetences(ConversionCompetencesExtraites.Convertir(extraites));
                    analysees++;

                    if (profil is not null && offre.Competences.Count > 0)
                    {
                        var resultat = CalculateurCorrespondance.Calculer(profil, offre.Competences);
                        offre.EnregistrerScore(ScoreCorrespondance.Creer(
                            resultat.Valeur,
                            resultat.PointsForts,
                            resultat.Manques,
                            maintenantUtc));
                    }
                }
                catch (ServiceIaIndisponibleException ex)
                {
                    iaDisponible = false;
                    logger.LogWarning("Analyse IA des offres suggérées interrompue : {Message}", ex.Message);
                    erreurs.Add($"Analyse IA indisponible, les offres restantes sont enregistrées sans score : {ex.Message}");
                }
            }

            await offreSuggereeRepository.AjouterAsync(offre, cancellationToken);
            enregistrees++;
        }

        if (enregistrees > 0)
        {
            await unitOfWork.SauvegarderAsync(cancellationToken);
        }

        logger.LogInformation(
            "Collecte des offres suggérées ({Fournisseur}) : {Recherches} recherches, {Trouvees} offres trouvées, "
            + "{Nouvelles} nouvelles, {Analysees} analysées, {Erreurs} erreurs.",
            fournisseur.Nom, recherches, trouvees, enregistrees, analysees, erreurs.Count);

        return new CollecteResultatDto(fournisseur.Nom, recherches, trouvees, enregistrees, analysees, erreurs);
    }

    /// <summary>
    /// Crée la suggestion en tronquant les textes trop longs ; retourne <c>null</c> (et journalise) si l'offre
    /// reste invalide (titre ou URL absents, URL non http(s), par exemple).
    /// </summary>
    private OffreSuggeree? CreerSuggestion(OffreExterne externe, DateTime maintenantUtc)
    {
        try
        {
            return OffreSuggeree.Creer(
                fournisseur.Nom,
                externe.IdExterne.Trim(),
                Troncature.Tronquer(externe.Titre?.Trim(), OffreSuggeree.LongueurMaxTitre),
                Troncature.Tronquer(
                    string.IsNullOrWhiteSpace(externe.NomEntreprise) ? NomEntrepriseInconnue : externe.NomEntreprise.Trim(),
                    OffreSuggeree.LongueurMaxNomEntreprise),
                externe.Url,
                Troncature.Tronquer(externe.Extrait?.Trim(), OffreSuggeree.LongueurMaxExtrait),
                maintenantUtc,
                Troncature.Tronquer(externe.Lieu?.Trim(), OffreSuggeree.LongueurMaxLieu),
                externe.DatePublication,
                CreerSalaire(externe.SalaireMin, externe.SalaireMax));
        }
        catch (DomainException ex)
        {
            logger.LogWarning(
                "Offre « {IdExterne} » ({Fournisseur}) ignorée : {Message}",
                externe.IdExterne, fournisseur.Nom, ex.Message);
            return null;
        }
    }

    /// <summary>Salaire si la fourchette est cohérente ; sinon <c>null</c> (donnée de la source ignorée).</summary>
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
