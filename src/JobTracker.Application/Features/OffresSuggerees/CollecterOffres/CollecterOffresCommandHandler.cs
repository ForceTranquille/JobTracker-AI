using JobTracker.Application.Abstractions.Alertes;
using JobTracker.Application.Abstractions.Ia;
using JobTracker.Application.Abstractions.Offres;
using JobTracker.Application.Abstractions.Persistence;
using JobTracker.Application.Common.Competences;
using JobTracker.Application.Common.Options;
using JobTracker.Application.Common.Texte;
using JobTracker.Application.Dtos;
using JobTracker.Domain.Common;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Referentiels;
using JobTracker.Domain.Services;
using JobTracker.Domain.ValueObjects;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobTracker.Application.Features.OffresSuggerees.CollecterOffres;

/// <summary>
/// Collecte les offres auprès des sources configurées (<see cref="IFournisseurOffres"/> : Adzuna, Jooble ou les
/// offres d'exemple), les déduplique, les analyse et les enregistre.
/// </summary>
/// <remarks>
/// <list type="bullet">
/// <item>Recherches : chaque veille active (mots-clés × villes, dans son pays) ; sans veille active, les
/// mots-clés et villes de la configuration (<c>Offres:Collecte</c>) au Canada. S'y ajoute une recherche par
/// employeur pour chaque entreprise suivie, dans chaque pays des veilles actives (Canada à défaut).</item>
/// <item>Chaque recherche est envoyée à toutes les sources qui prennent le pays en charge
/// (<see cref="IFournisseurOffres.PrendEnCharge"/>).</item>
/// <item>Une recherche en échec (<see cref="FournisseurOffresIndisponibleException"/>) est journalisée et signalée
/// dans <see cref="CollecteResultatDto.Erreurs"/> ; les autres recherches continuent.</item>
/// <item>Doublons écartés : même source et même identifiant externe dans la collecte en cours, ou déjà
/// enregistrés ; puis même annonce publiée par une autre source (<see cref="SignatureOffre"/> : employeur, intitulé
/// et ville, dans les <see cref="RegistreDoublons.JoursFenetre"/> derniers jours). La première source gardée
/// l'emporte ; le nombre d'annonces écartées est renvoyé dans <see cref="CollecteResultatDto.Doublons"/>.</item>
/// <item>Au plus <see cref="OptionsCollecte.MaxAnalysesIaParCollecte"/> nouvelles offres sont analysées par l'IA
/// (titre + extrait). Si l'IA est indisponible, l'offre est enregistrée sans compétences ni score, et les
/// analyses suivantes ne sont pas tentées.</item>
/// <item>Le mode de travail (hybride, télétravail, présentiel) est déduit du texte de chaque offre.</item>
/// <item>Alertes : les nouvelles offres dont le score atteint <see cref="OptionsAlertes.SeuilScore"/> (80 par
/// défaut) sont envoyées en une seule alerte (<see cref="IServiceAlertes"/> : courriel, ntfy). Un canal en panne
/// est signalé dans <see cref="CollecteResultatDto.Erreurs"/> sans annuler la collecte.</item>
/// <item>Une seule collecte s'exécute à la fois (collecte quotidienne et « Actualiser » simultanés) : la seconde
/// attend la fin de la première, puis ne trouve que des doublons.</item>
/// </list>
/// </remarks>
public sealed class CollecterOffresCommandHandler(
    IEnumerable<IFournisseurOffres> fournisseurs,
    IOffreSuggereeRepository offreSuggereeRepository,
    IVeilleRepository veilleRepository,
    IEntrepriseSuivieRepository entrepriseSuivieRepository,
    IProfilRepository profilRepository,
    IServiceIa serviceIa,
    IServiceAlertes serviceAlertes,
    IUnitOfWork unitOfWork,
    IOptions<OptionsCollecte> options,
    IOptions<OptionsAlertes> optionsAlertes,
    TimeProvider timeProvider,
    ILogger<CollecterOffresCommandHandler> logger) : IRequestHandler<CollecterOffresCommand, CollecteResultatDto>
{
    /// <summary>Nombre maximal d'offres demandées par recherche, quelle que soit la configuration.</summary>
    public const int NombreMaxParRechercheAbsolu = 50;

    /// <summary>Longueur maximale du texte envoyé au service d'IA.</summary>
    public const int LongueurMaxTexteAnalyse = 20_000;

    /// <summary>Nom utilisé quand la source ne précise pas l'employeur.</summary>
    public const string NomEntrepriseInconnue = "Entreprise non précisée";

    /// <summary>Nom de veille enregistré sur les offres trouvées par une recherche d'entreprise suivie.</summary>
    public const string NomVeilleEntrepriseSuivie = "Entreprise suivie";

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

    /// <summary>Recherche à lancer, avec la veille qui l'a demandée (<c>null</c> pour la configuration).</summary>
    private sealed record Recherche(CritereRecherche Critere, string? NomVeille);

    /// <summary>Offre trouvée, avec la source, le pays et la veille qui l'ont trouvée.</summary>
    private sealed record Trouvaille(OffreExterne Offre, string Source, string Pays, string? NomVeille);

    private async Task<CollecteResultatDto> CollecterAsync(CancellationToken cancellationToken)
    {
        var configuration = options.Value;
        var sources = fournisseurs.ToList();
        var erreurs = new List<string>();
        var lancees = 0;
        var trouvees = 0;
        var sourcesUtilisees = new List<string>();

        // 1. Recherches (veilles × villes × sources), doublons de la collecte en cours écartés.
        var recherches = await PlanifierAsync(configuration, cancellationToken);
        var vues = new HashSet<string>(StringComparer.Ordinal);
        var candidates = new List<Trouvaille>();
        foreach (var recherche in recherches)
        {
            var critere = recherche.Critere;
            foreach (var fournisseur in sources.Where(f => f.PrendEnCharge(critere.Pays)))
            {
                lancees++;
                if (!sourcesUtilisees.Contains(fournisseur.Nom))
                {
                    sourcesUtilisees.Add(fournisseur.Nom);
                }

                IReadOnlyList<OffreExterne> resultats;
                try
                {
                    resultats = await fournisseur.RechercherAsync(critere, cancellationToken);
                }
                catch (FournisseurOffresIndisponibleException ex)
                {
                    logger.LogWarning(
                        "Recherche d'offres « {MotsCles} » à {Lieu} ({Pays}) en échec ({Fournisseur}) : {Message}",
                        critere.MotsCles, critere.Lieu, critere.Pays, fournisseur.Nom, ex.Message);
                    erreurs.Add($"{fournisseur.Nom}, « {critere.MotsCles} » {DecrireLieu(critere)} : {ex.Message}");
                    continue;
                }

                trouvees += resultats.Count;
                foreach (var resultat in resultats)
                {
                    if (resultat is not null
                        && !string.IsNullOrWhiteSpace(resultat.IdExterne)
                        && vues.Add($"{fournisseur.Nom}\u001f{resultat.IdExterne.Trim()}"))
                    {
                        candidates.Add(new Trouvaille(resultat, fournisseur.Nom, critere.Pays, recherche.NomVeille));
                    }
                }
            }
        }

        // 2. Offres déjà enregistrées pour leur source écartées.
        var nouvelles = new List<Trouvaille>();
        foreach (var candidate in candidates)
        {
            if (!await offreSuggereeRepository.ExisteAsync(candidate.Source, candidate.Offre.IdExterne.Trim(), cancellationToken))
            {
                nouvelles.Add(candidate);
            }
        }

        // 2 bis. Même annonce déjà connue par une autre source (employeur, intitulé et ville) : écartée.
        var maintenantUtc = timeProvider.GetUtcNow().UtcDateTime;
        var doublons = 0;
        if (nouvelles.Count > 0)
        {
            var registre = RegistreDoublons.Construire(
                await offreSuggereeRepository.ListerAsync(null, null, cancellationToken),
                maintenantUtc);
            var uniques = new List<Trouvaille>(nouvelles.Count);
            foreach (var trouvaille in nouvelles)
            {
                var signature = SignatureOffre.Calculer(
                    trouvaille.Offre.Titre,
                    trouvaille.Offre.NomEntreprise,
                    trouvaille.Offre.Lieu);
                if (registre.ExisteDansUneAutreSource(signature, trouvaille.Source))
                {
                    doublons++;
                    continue;
                }

                registre.Ajouter(signature, trouvaille.Source);
                uniques.Add(trouvaille);
            }

            nouvelles = uniques;
        }

        // 3. Création, analyse et score.
        var profil = await profilRepository.ObtenirAsync(cancellationToken);
        var analysesRestantes = Math.Max(0, configuration.MaxAnalysesIaParCollecte);
        var iaDisponible = true;
        var enregistrees = 0;
        var analysees = 0;
        var offresEnregistrees = new List<OffreSuggeree>();

        foreach (var trouvaille in nouvelles)
        {
            var offre = CreerSuggestion(trouvaille, maintenantUtc);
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
            offresEnregistrees.Add(offre);
            enregistrees++;
        }

        if (enregistrees > 0)
        {
            await unitOfWork.SauvegarderAsync(cancellationToken);
        }

        // 4. Alerte des meilleures nouvelles offres, une fois qu'elles sont bien enregistrées.
        await AlerterAsync(offresEnregistrees, erreurs, cancellationToken);

        var nomSources = sourcesUtilisees.Count > 0
            ? string.Join(" + ", sourcesUtilisees)
            : string.Join(" + ", sources.Select(f => f.Nom));

        logger.LogInformation(
            "Collecte des offres suggérées ({Fournisseur}) : {Recherches} recherches, {Trouvees} offres trouvées, "
            + "{Nouvelles} nouvelles, {Doublons} doublons d'une autre source, {Analysees} analysées, {Erreurs} erreurs.",
            nomSources, lancees, trouvees, enregistrees, doublons, analysees, erreurs.Count);

        return new CollecteResultatDto(nomSources, lancees, trouvees, enregistrees, analysees, erreurs, doublons);
    }

    /// <summary>
    /// Envoie une alerte pour les nouvelles offres dont le score atteint le seuil ; les échecs des canaux sont
    /// ajoutés à <paramref name="erreurs"/>.
    /// </summary>
    private async Task AlerterAsync(
        IReadOnlyList<OffreSuggeree> offres,
        List<string> erreurs,
        CancellationToken cancellationToken)
    {
        var configuration = optionsAlertes.Value;
        if (!configuration.Active || offres.Count == 0)
        {
            return;
        }

        var seuil = Math.Clamp(configuration.SeuilScore, ScoreCorrespondance.ValeurMin, ScoreCorrespondance.ValeurMax);
        var retenues = SelectionnerPourAlerte(offres, seuil, configuration.MaxOffresParAlerte);
        if (retenues.Count == 0)
        {
            return;
        }

        var echecs = await serviceAlertes.EnvoyerAsync(retenues, seuil, cancellationToken);
        erreurs.AddRange(echecs);
        logger.LogInformation(
            "Alerte : {Nombre} nouvelles offres à {Seuil} % ou plus, {Echecs} canaux en échec.",
            retenues.Count, seuil, echecs.Count);
    }

    /// <summary>
    /// Offres dont le score atteint <paramref name="seuil"/>, meilleur score d'abord, limitées à
    /// <paramref name="maximum"/> (au moins une).
    /// </summary>
    public static IReadOnlyList<OffreAlerte> SelectionnerPourAlerte(
        IEnumerable<OffreSuggeree> offres,
        int seuil,
        int maximum)
        => offres
            .Where(o => o.Score is not null && o.Score.Valeur >= seuil)
            .OrderByDescending(o => o.Score!.Valeur)
            .ThenBy(o => o.Titre, StringComparer.CurrentCultureIgnoreCase)
            .Take(Math.Max(1, maximum))
            .Select(o => new OffreAlerte(
                o.Titre, o.NomEntreprise, o.Lieu, o.Score!.Valeur, o.Url, o.Source, o.NomVeille, o.ModeTravail))
            .ToList();

    /// <summary>
    /// Liste des recherches : veilles actives (ou configuration à défaut), puis entreprises suivies.
    /// </summary>
    private async Task<List<Recherche>> PlanifierAsync(OptionsCollecte configuration, CancellationToken cancellationToken)
    {
        var joursMax = Math.Max(1, configuration.JoursMax);
        var nombreMax = Math.Clamp(configuration.NombreMaxParRecherche, 1, NombreMaxParRechercheAbsolu);
        var recherches = new List<Recherche>();

        var veilles = (await veilleRepository.ListerAsync(cancellationToken)).Where(v => v.Active).ToList();
        if (veilles.Count > 0)
        {
            foreach (var veille in veilles)
            {
                IReadOnlyList<string> lieux = veille.Lieux.Count > 0 ? veille.Lieux : new[] { string.Empty };
                foreach (var lieu in lieux)
                {
                    recherches.Add(new Recherche(
                        new CritereRecherche(veille.MotsCles, lieu, joursMax, nombreMax, veille.Pays),
                        veille.Nom));
                }
            }
        }
        else
        {
            foreach (var motsCles in configuration.ObtenirMotsCles())
            {
                foreach (var lieu in configuration.ObtenirLieux())
                {
                    recherches.Add(new Recherche(
                        new CritereRecherche(motsCles, lieu, joursMax, nombreMax, PaysRecherche.ParDefaut),
                        null));
                }
            }
        }

        var pays = veilles.Select(v => v.Pays).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        if (pays.Count == 0)
        {
            pays.Add(PaysRecherche.ParDefaut);
        }

        foreach (var entreprise in await entrepriseSuivieRepository.ListerAsync(cancellationToken))
        {
            foreach (var code in pays)
            {
                recherches.Add(new Recherche(
                    new CritereRecherche(entreprise.Nom, string.Empty, joursMax, nombreMax, code, RechercheEntreprise: true),
                    NomVeilleEntrepriseSuivie));
            }
        }

        return recherches;
    }

    private static string DecrireLieu(CritereRecherche critere)
    {
        var pays = PaysRecherche.Tous.TryGetValue(critere.Pays, out var info) ? info.Libelle : critere.Pays;
        return string.IsNullOrWhiteSpace(critere.Lieu) ? $"({pays})" : $"à {critere.Lieu} ({pays})";
    }

    /// <summary>
    /// Crée la suggestion en tronquant les textes trop longs ; retourne <c>null</c> (et journalise) si l'offre
    /// reste invalide (titre ou URL absents, URL non http(s), par exemple).
    /// </summary>
    private OffreSuggeree? CreerSuggestion(Trouvaille trouvaille, DateTime maintenantUtc)
    {
        var externe = trouvaille.Offre;
        try
        {
            return OffreSuggeree.Creer(
                trouvaille.Source,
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
                CreerSalaire(externe.SalaireMin, externe.SalaireMax),
                trouvaille.Pays,
                trouvaille.NomVeille,
                DetecteurModeTravail.Detecter(externe.Titre, externe.Lieu, externe.Extrait));
        }
        catch (DomainException ex)
        {
            logger.LogWarning(
                "Offre « {IdExterne} » ({Fournisseur}) ignorée : {Message}",
                externe.IdExterne, trouvaille.Source, ex.Message);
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
