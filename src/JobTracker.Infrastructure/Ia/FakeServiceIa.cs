using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using JobTracker.Application.Abstractions.Ia;
using JobTracker.Application.Features.Candidatures.GenererCvAdapte;
using JobTracker.Application.Features.Radar.CourrielSpontane;
using JobTracker.Domain.Enums;

namespace JobTracker.Infrastructure.Ia;

/// <summary>
/// Service d'IA factice et déterministe, utilisé par défaut (développement, tests, démonstration hors ligne).
/// Il détecte les compétences par mots-clés, en tenant compte des sections de l'offre, et renvoie une lettre
/// de substitution fixe, clairement identifiée.
/// </summary>
/// <remarks>
/// <para><b>Reconnaissance.</b> Un dictionnaire associe chaque compétence (nom canonique renvoyé) à ses variantes
/// d'écriture (« Windows Forms » → « WinForms », « K8s » → « Kubernetes »…). Une variante ne doit pas être collée
/// à une lettre, un chiffre ou un symbole de nom technique : « Java » n'est pas trouvé dans « JavaScript »,
/// « .NET » ne l'est pas dans « ASP.NET », « C# » et « C++ » restent distincts. Les accents sont ignorés ; les
/// mots ambigus (« React », « Spring », « REST », « Go ») ne sont reconnus qu'avec leur casse exacte.</para>
/// <para><b>Sections.</b> Le texte est lu ligne par ligne. Une ligne courte qui n'est pas une puce et qui contient
/// un mot-clé de titre change la section courante :</para>
/// <list type="bullet">
/// <item>« atouts », « souhaité(e)s », « un plus », « nice to have », « assets », « preferred », « bonus »,
/// « additional skills »… → compétences <b>souhaitées</b> ;</item>
/// <item>« exigences », « requis », « obligatoire », « qualifications », « required », « must have »,
/// « profil recherché », « ce qu'on recherche », « skills »… → compétences <b>obligatoires</b> ;</item>
/// <item>« environnement technologique », « stack », « outils », « technologies »… → <b>souhaitées</b>
/// (l'environnement décrit le poste, il n'exige rien) ;</item>
/// <item>« responsabilités », « description », « mandat », « avantages »… et le texte avant le premier titre →
/// <b>obligatoires</b> (une technologie citée dans les tâches du poste est considérée comme nécessaire).</item>
/// </list>
/// <para>Une ligne du type « Atouts : Angular, Docker » sert à la fois de titre et de contenu. Sur une même ligne,
/// une marque explicite l'emporte sur la section : « (atout) », « un atout », « asset », « is a plus »,
/// « idéalement » → souhaitée ; « requis », « obligatoire », « required », « must » → obligatoire.</para>
/// <para><b>Années.</b> « 5 ans », « 3+ années », « 5+ years », « 2 yrs », « 3 à 5 ans » (borne basse) sur la même
/// ligne qu'une compétence donnent son nombre minimal d'années ; s'il y a plusieurs mentions, la plus proche de
/// la compétence est retenue. Les valeurs hors de 0 à 30 sont ignorées (« 50 ans d'existence »).</para>
/// <para><b>Fusion.</b> Une compétence trouvée plusieurs fois est obligatoire si l'une de ses occurrences l'est,
/// et garde le plus grand nombre d'années. Les compétences sont renvoyées dans l'ordre de leur première
/// apparition.</para>
/// </remarks>
public sealed class FakeServiceIa : IServiceIa
{
    /// <summary>Nombre maximal de caractères d'une ligne pouvant être un titre de section.</summary>
    private const int LongueurMaxTitre = 80;

    /// <summary>Nombre maximal de mots d'un titre de section qui ne se termine pas par « : ».</summary>
    private const int MotsMaxTitreSansDeuxPoints = 8;

    /// <summary>Nombre maximal d'années retenu (au-delà, la mention n'est pas une exigence).</summary>
    private const int AnneesMax = 30;

    private const RegexOptions OptionsInsensibles =
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled;

    /// <summary>
    /// Compétences reconnues : nom canonique, puis variantes. Une variante est un texte littéral, sauf si elle
    /// commence par <c>re:</c> (expression régulière telle quelle, utilisée pour les mots ambigus).
    /// </summary>
    private static readonly (string Nom, string[] Variantes)[] _dictionnaire =
    [
        // Langages et plateformes Microsoft
        C("C#", "C#", "C Sharp", "CSharp"),
        C(".NET", ".NET Core", ".NET Framework", ".NET", "dotnet", "dot net"),
        C("ASP.NET Core", "ASP.NET Core", "ASP.NET MVC", "ASP.NET Web API", "ASP.NET"),
        C("Entity Framework", "Entity Framework Core", "Entity Framework", "EF Core", "EF6"),
        C("LINQ", "LINQ"),
        C("WPF", "WPF", "Windows Presentation Foundation"),
        C("WinForms", "WinForms", "Windows Forms", "Win Forms"),
        C("WinUI", "WinUI"),
        C("MFC", "MFC"),
        C("Blazor", "Blazor"),

        // Web
        C("Angular", "Angular", "AngularJS"),
        C("React", "React.js", "ReactJS", "re:(?-i:React)"),
        C("Next.js", "Next.js", "NextJS"),
        C("Vue.js", "Vue.js", "VueJS", "Vue 3"),
        C("TypeScript", "TypeScript"),
        C("JavaScript", "JavaScript", "ECMAScript", "re:(?-i:JS)"),
        C("Node.js", "Node.js", "NodeJS", "Node JS"),

        // Autres langages
        C("Java", "Java"),
        C("Spring", "Spring Boot", "re:(?-i:Spring)"),
        C("Python", "Python"),
        C("C++", "C++", "CPP"),
        C("Go", "Golang", "re:(?-i:Go)(?=\\s*(?:[,/;)]|$))"),

        // Bases de données
        C("SQL Server", "Microsoft SQL Server", "SQL Server", "MS SQL", "MSSQL", "T-SQL", "TSQL"),
        C("SQL", "re:(?<!\\b(?:MS|T)[\\s-]?)SQL(?!\\s*Server)"),
        C("PostgreSQL", "PostgreSQL", "Postgres"),
        C("MySQL", "MySQL"),
        C("Oracle", "Oracle"),
        C("MongoDB", "MongoDB", "Mongo"),
        C("Cosmos DB", "Cosmos DB", "CosmosDB"),
        C("Redis", "Redis"),

        // Infonuagique et DevOps
        C("Azure", "Microsoft Azure", "re:Azure(?!\\s+DevOps)"),
        C("Azure DevOps", "Azure DevOps", "VSTS", "TFS"),
        C("AWS", "AWS", "Amazon Web Services"),
        C("GCP", "GCP", "Google Cloud Platform", "Google Cloud"),
        C("Docker", "Docker"),
        C("Kubernetes", "Kubernetes", "K8s", "AKS", "EKS", "GKE"),
        C("OpenShift", "OpenShift"),
        C("Terraform", "Terraform"),
        C("Bicep", "Bicep"),
        C("GitHub Actions", "GitHub Actions"),
        C("GitLab", "GitLab CI", "GitLab"),
        C("Jenkins", "Jenkins"),
        C("Git", "Git"),
        C(
            "CI/CD",
            "CI/CD", "CI / CD", "CICD", "intégration continue", "déploiement continu", "livraison continue",
            "continuous integration", "continuous delivery", "continuous deployment"),

        // Messagerie et architecture
        C("Kafka", "Apache Kafka", "Kafka"),
        C("RabbitMQ", "RabbitMQ"),
        C("Event Hubs", "Event Hubs", "Event Hub", "EventHubs", "EventHub"),
        C("Service Bus", "Service Bus", "ServiceBus"),
        C("Microservices", "microservices", "microservice", "micro-services", "micro-service"),
        C("REST", "RESTful", "re:(?-i:REST)"),
        C("GraphQL", "GraphQL"),
        C("gRPC", "gRPC"),

        // Méthodes et qualité
        C("Agile", "Agile", "agilité", "méthodes agiles", "méthodologies agiles"),
        C("Scrum", "Scrum"),
        C("TDD", "TDD", "Test-Driven Development", "développement piloté par les tests"),
        C(
            "Tests automatisés",
            "tests automatisés", "tests unitaires", "tests d'intégration", "automated tests", "automated testing",
            "unit tests", "unit testing", "xUnit", "NUnit", "MSTest"),

        // Écosystème Microsoft 365
        C("Power Platform", "Power Platform", "Power Apps", "PowerApps", "Power Automate"),
        C("Dynamics 365", "Dynamics 365", "D365", "Dynamics CRM"),
        C("SharePoint", "SharePoint"),

        // Intelligence artificielle
        C(
            "IA générative",
            "IA générative", "intelligence artificielle générative", "generative AI", "GenAI", "LLM", "LLMs",
            "grands modèles de langage", "large language models", "Azure OpenAI", "OpenAI"),
        C(
            "Machine learning",
            "machine learning", "apprentissage automatique", "apprentissage machine", "deep learning",
            "apprentissage profond"),
    ];

    /// <summary>Expressions de recherche, une par compétence, dans l'ordre du dictionnaire.</summary>
    private static readonly Regex[] _expressions = [.. _dictionnaire.Select(e => CreerExpression(e.Variantes))];

    // ----- Titres de section (texte en minuscules, sans accents) -----

    private static readonly Regex _titreSouhaitee = new(
        @"\b(atouts?|souhaite(e|s|es)?|un plus|nice[- ]to[- ]haves?|assets?|preferred|bonus|desired|"
        + @"additional|pluses|optionnel(le)?s?|optional)\b",
        OptionsInsensibles);

    private static readonly Regex _titreObligatoire = new(
        @"\b(exigences?|requis(e|es)?|obligatoires?|qualifications?|required|requirements?|must[- ]haves?|"
        + @"profil recherche|votre profil|ton profil|ce qu'on recherche|ce que (nous recherchons|l'on recherche|"
        + @"l'on cherche|nous cherchons)|ce que (tu apportes|vous apportez)|what (we're|we are) looking for|"
        + @"what you bring|competences|skills)\b",
        OptionsInsensibles);

    private static readonly Regex _titreEnvironnement = new(
        @"\b(environnement (technologique|technique|de travail)|stack|outils|tools|technologies)\b",
        OptionsInsensibles);

    private static readonly Regex _titreAutre = new(
        @"\b(responsabilites|responsibilities|description|mandats?|taches|defis|avantages|benefits|"
        + @"ce que nous offrons|we offer|about|a propos|qui sommes-nous|ton role|votre role|role|"
        + @"what you'll do|duties|pourquoi|why)\b",
        OptionsInsensibles);

    // ----- Marques sur la ligne (texte en minuscules, sans accents) -----

    private static readonly Regex _marqueSouhaitee = new(
        @"\(\s*atouts?\s*\)|\batouts?\b|\bassets?\b|\b(is|be|would be) a plus\b|\bun plus\b|\bnice[- ]to[- ]have\b|"
        + @"\bpreferred\b|\bsouhaite(e|s|es)?\b|\bideal(ement|ly)\b|\bbonus\b|\bpluses\b",
        OptionsInsensibles);

    private static readonly Regex _marqueObligatoire = new(
        @"\brequis(e|es)?\b|\bobligatoires?\b|\brequired\b|\bmust\b|\bessentiel(le)?s?\b|\bexige(e|s|es)?\b",
        OptionsInsensibles);

    // ----- Années d'expérience (texte en minuscules, sans accents) -----

    /// <summary>« 3 à 5 ans », « 3-5 years » : la borne basse est retenue.</summary>
    private static readonly Regex _anneesIntervalle = new(
        @"\b(\d{1,2})\s*(?:a|-|–|to)\s*\d{1,2}\s*\+?\s*(?:ans?|annees?|years?|yrs?)\b",
        OptionsInsensibles);

    /// <summary>« 1 an », « 5 ans », « 3+ années », « 5 + years », « 2 yrs ».</summary>
    private static readonly Regex _anneesSimples = new(
        @"\b(\d{1,2})\s*\+?\s*(?:ans?|annees?|years?|yrs?)\b",
        OptionsInsensibles);

    /// <summary>Puce de liste au début d'une ligne (« - », « • », « * », « 1. »…).</summary>
    private static readonly Regex _puce = new(
        @"^\s*(?:[-•*·▪–—○✓➢►]|\d{1,2}[.)])\s+",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Marques de titre Markdown retirées avant l'analyse (« ## », « ** »).</summary>
    private static readonly Regex _decorationsTitre = new(
        @"^\s*#{1,6}\s*|\*\*|__",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    /// <summary>Séparateurs d'une énumération sur une ligne (« C#, WPF », « C# et WPF », « C#/WPF »).</summary>
    private static readonly Regex _separateursSegments = new(
        @"[,;/]|\s(?:et|and|ou|or)\s",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    private static readonly Regex _sautsDeLigne = new(@"\r\n|\r|\n", RegexOptions.Compiled);

    private static readonly Regex _mots = new(@"\S+", RegexOptions.Compiled);

    private enum Section
    {
        Obligatoire,
        Souhaitee,
        Environnement,
        Autre,
    }

    /// <inheritdoc />
    public Task<IReadOnlyList<CompetenceExtraite>> ExtraireCompetencesAsync(
        string texte,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(texte))
        {
            return Task.FromResult<IReadOnlyList<CompetenceExtraite>>([]);
        }

        return Task.FromResult(Extraire(texte));
    }

    /// <inheritdoc />
    /// <remarks>
    /// Sans modèle, le contenu n'est pas lu : seul le nom du fichier sert d'indice (« relevé », « équivalence »,
    /// « MIFI », « diplôme »…). Les autres champs restent vides et l'utilisateur remplit la fiche lui-même.
    /// </remarks>
    public Task<DocumentDiplomeLu> LireDocumentDiplomeAsync(
        string nomFichier,
        byte[] contenu,
        string typeContenu,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var nom = SansAccents(nomFichier ?? string.Empty).ToLowerInvariant();
        TypePieceDiplome? type =
            nom.Contains("releve", StringComparison.Ordinal) || nom.Contains("notes", StringComparison.Ordinal)
                ? TypePieceDiplome.ReleveNotes
            : nom.Contains("equivalence", StringComparison.Ordinal) || nom.Contains("mifi", StringComparison.Ordinal)
                || nom.Contains("comparative", StringComparison.Ordinal)
                ? TypePieceDiplome.Equivalence
            : nom.Contains("diplome", StringComparison.Ordinal) || nom.Contains("attestation", StringComparison.Ordinal)
                ? TypePieceDiplome.Diplome
            : null;

        return Task.FromResult(DocumentDiplomeLu.Vide with { TypePiece = type });
    }

    /// <summary>Retire les accents (« Relevé » → « Releve »).</summary>
    private static string SansAccents(string texte)
    {
        var decompose = texte.Normalize(NormalizationForm.FormD);
        var resultat = new StringBuilder(decompose.Length);
        foreach (var c in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                resultat.Append(c);
            }
        }

        return resultat.ToString();
    }

    /// <inheritdoc />
    public Task<string> GenererTexteAsync(
        string instructionSysteme,
        string demande,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (demande.StartsWith(GenererCvAdapteCommandHandler.EnteteDemande, StringComparison.Ordinal))
        {
            return Task.FromResult(GenererCvFactice(demande));
        }

        if (demande.StartsWith(RedigerCourrielSpontaneCommandHandler.EnteteDemande, StringComparison.Ordinal))
        {
            return Task.FromResult(GenererCourrielFactice(demande));
        }

        // Texte fixe : les données reçues ne sont pas reprises, pour rester déterministe et ne rien inventer.
        string[] lignes =
        [
            "[Lettre factice générée par FakeServiceIa — aucune IA n'a été appelée]",
            "",
            "Madame, Monsieur,",
            "",
            "Ceci est une lettre de motivation de substitution, produite par le service d'IA factice "
            + "de JobTracker-AI. Elle permet de tester le parcours complet sans clé d'API ni connexion réseau.",
            "",
            "Pour obtenir une lettre rédigée à partir de votre profil et de l'offre, configurez « Ia:Fournisseur » "
            + "à « Claude » et définissez « Ia:CleApi » dans les secrets utilisateur.",
            "",
            "Veuillez agréer, Madame, Monsieur, l'expression de mes salutations distinguées.",
        ];
        var texte = string.Join('\n', lignes);

        return Task.FromResult(texte);
    }

    /// <summary>
    /// Courriel de candidature spontanée factice (« Objet : », ligne vide, corps) : il ne reprend que l'entreprise,
    /// le destinataire, le nom, le titre et les compétences présents dans la demande.
    /// </summary>
    private static string GenererCourrielFactice(string demande)
    {
        var lignes = demande.Replace("\r\n", "\n").Split('\n');
        string Lire(string prefixe) =>
            lignes.FirstOrDefault(l => l.StartsWith(prefixe, StringComparison.Ordinal))?[prefixe.Length..].Trim() ?? string.Empty;

        var entreprise = Lire(RedigerCourrielSpontaneCommandHandler.PrefixeEntreprise);
        var destinataire = Lire(RedigerCourrielSpontaneCommandHandler.PrefixeContact);
        var nom = Lire(RedigerCourrielSpontaneCommandHandler.PrefixeNom);
        var titre = Lire(RedigerCourrielSpontaneCommandHandler.PrefixeTitre);
        var competences = Lire(RedigerCourrielSpontaneCommandHandler.PrefixeCompetences);
        var salutation = destinataire.Length > 0 ? $"Bonjour {destinataire.Split(" (")[0]}," : "Bonjour,";

        return string.Join('\n', new[]
        {
            $"Objet : Candidature spontanée – {titre}",
            "",
            salutation,
            "",
            $"Je m'intéresse beaucoup à {entreprise} et je me permets de vous écrire pour vous proposer ma candidature. "
            + $"Je suis {titre.ToLowerInvariant()}" + (competences.Length > 0 ? $", avec une expérience en {competences}." : "."),
            "",
            "Auriez-vous quelques minutes pour un court échange, ou puis-je vous faire parvenir mon CV ?",
            "",
            "Merci de votre attention,",
            nom,
            "",
            "[Courriel factice généré par FakeServiceIa — aucune IA n'a été appelée]",
        });
    }

    /// <summary>
    /// CV factice au format attendu (« # », « ## », « - ») : il ne reprend que les données du profil présentes
    /// dans la demande (nom, titre, années, compétences, CV actuel), compétences demandées par l'offre en premier.
    /// Rien n'est inventé.
    /// </summary>
    private static string GenererCvFactice(string demande)
    {
        var lignes = demande.Replace("\r\n", "\n").Split('\n');
        string Lire(string prefixe) =>
            lignes.FirstOrDefault(l => l.StartsWith(prefixe, StringComparison.Ordinal))?[prefixe.Length..].Trim() ?? string.Empty;

        var nom = Lire(GenererCvAdapteCommandHandler.PrefixeNom);
        var titre = Lire(GenererCvAdapteCommandHandler.PrefixeTitre);
        var annees = Lire(GenererCvAdapteCommandHandler.PrefixeAnnees);
        var demandees = Lire(GenererCvAdapteCommandHandler.PrefixeCompetencesOffre)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        var competences = Lire(GenererCvAdapteCommandHandler.PrefixeCompetences)
            .Split(", ", StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .OrderByDescending(c => demandees.Any(d => c.StartsWith(d, StringComparison.OrdinalIgnoreCase)))
            .ToList();

        var debutCv = Array.FindIndex(lignes, l => l.Trim() == "<cv>");
        var finCv = Array.FindIndex(lignes, l => l.Trim() == "</cv>");
        var cvActuel = debutCv >= 0 && finCv > debutCv
            ? lignes[(debutCv + 1)..finCv].Select(l => l.TrimEnd()).Where(l => l.Length > 0).ToList()
            : new List<string>();

        var cv = new StringBuilder();
        cv.AppendLine($"# {(nom.Length > 0 ? nom : "Candidat")}");
        cv.AppendLine(titre);
        cv.AppendLine();
        cv.AppendLine("## Profil");
        cv.AppendLine($"{titre} cumulant {annees} an(s) d'expérience. "
            + "[CV factice généré par FakeServiceIa : configurez « Ia:Fournisseur » à « Claude » pour une version rédigée.]");
        cv.AppendLine();
        cv.AppendLine("## Compétences clés");
        foreach (var competence in competences)
        {
            cv.AppendLine($"- {competence}");
        }

        if (cvActuel.Count > 0)
        {
            cv.AppendLine();
            cv.AppendLine("## Expérience professionnelle");
            foreach (var ligne in cvActuel)
            {
                cv.AppendLine(ligne.StartsWith("- ", StringComparison.Ordinal) ? ligne : $"- {ligne.Trim()}");
            }
        }

        return cv.ToString().TrimEnd();
    }

    /// <summary>Analyse le texte ligne par ligne et fusionne les occurrences de chaque compétence.</summary>
    private static IReadOnlyList<CompetenceExtraite> Extraire(string texte)
    {
        // Index de la compétence dans le dictionnaire → (obligatoire, années, ordre de première apparition).
        var trouvees = new Dictionary<int, (bool Obligatoire, int? Annees, int Ordre)>();
        var section = Section.Autre;
        var ordre = 0;

        foreach (var ligneBrute in _sautsDeLigne.Split(texte))
        {
            var ligne = PreparerLigne(ligneBrute);
            if (ligne.Length == 0)
            {
                continue;
            }

            var occurrences = TrouverCompetences(ligne);
            var minuscules = ligne.ToLowerInvariant();
            var estPuce = _puce.IsMatch(ligne);

            if (occurrences.Count == 0)
            {
                // Ligne sans compétence : peut-être un titre de section.
                if (!estPuce && EstTitre(minuscules) && ClasserTitre(minuscules) is { } nouvelleSection)
                {
                    section = nouvelleSection;
                }

                continue;
            }

            // « Atouts : Angular, Docker » : la partie avant « : » est un titre qui vaut pour la ligne et la suite.
            var sectionLigne = section;
            var deuxPoints = minuscules.IndexOf(':');
            if (!estPuce && deuxPoints > 0 && deuxPoints <= LongueurMaxTitre
                && ClasserTitre(minuscules[..deuxPoints]) is { } sectionEnTete)
            {
                section = sectionEnTete;
                sectionLigne = sectionEnTete;
            }

            var obligatoire = DeterminerImportance(minuscules, sectionLigne);
            var annees = TrouverAnnees(minuscules);
            var segments = DecouperSegments(minuscules);

            foreach (var (index, position) in occurrences)
            {
                var anneesCompetence = AnneesLesPlusProches(annees, segments, position);
                if (trouvees.TryGetValue(index, out var existante))
                {
                    trouvees[index] = (
                        existante.Obligatoire || obligatoire,
                        Maximum(existante.Annees, anneesCompetence),
                        existante.Ordre);
                }
                else
                {
                    trouvees[index] = (obligatoire, anneesCompetence, ordre++);
                }
            }
        }

        return trouvees
            .OrderBy(t => t.Value.Ordre)
            .Select(t => new CompetenceExtraite(_dictionnaire[t.Key].Nom, t.Value.Obligatoire, t.Value.Annees))
            .ToList();
    }

    /// <summary>
    /// Retire les accents, les espaces insécables, les apostrophes typographiques et les décorations Markdown.
    /// La casse est conservée (variantes sensibles à la casse).
    /// </summary>
    private static string PreparerLigne(string ligne)
    {
        var texte = RetirerDiacritiques(ligne)
            .Replace('\u00A0', ' ')
            .Replace('\u202F', ' ')
            .Replace('’', '\'')
            .Replace('‘', '\'');
        return _decorationsTitre.Replace(texte, string.Empty).Trim();
    }

    /// <summary>Compétences présentes dans la ligne : (index dans le dictionnaire, position de la première occurrence).</summary>
    private static List<(int Index, int Position)> TrouverCompetences(string ligne)
    {
        var occurrences = new List<(int Index, int Position)>();
        for (var i = 0; i < _expressions.Length; i++)
        {
            var correspondance = _expressions[i].Match(ligne);
            if (correspondance.Success)
            {
                occurrences.Add((i, correspondance.Index));
            }
        }

        // Ordre d'apparition dans la ligne (et non ordre du dictionnaire).
        occurrences.Sort((a, b) => a.Position != b.Position ? a.Position.CompareTo(b.Position) : a.Index.CompareTo(b.Index));
        return occurrences;
    }

    /// <summary>Une ligne courte, terminée par « : » ou de quelques mots seulement.</summary>
    private static bool EstTitre(string minuscules)
    {
        // Une phrase (terminée par un point) n'est pas un titre : « Le bilinguisme est un atout. »
        if (minuscules.Length > LongueurMaxTitre || minuscules.EndsWith('.'))
        {
            return false;
        }

        return minuscules.EndsWith(':') || _mots.Count(minuscules) <= MotsMaxTitreSansDeuxPoints;
    }

    /// <summary>Section désignée par un titre ; les atouts sont testés en premier (« qualifications souhaitées »).</summary>
    private static Section? ClasserTitre(string minuscules)
    {
        if (_titreSouhaitee.IsMatch(minuscules))
        {
            return Section.Souhaitee;
        }

        if (_titreObligatoire.IsMatch(minuscules))
        {
            return Section.Obligatoire;
        }

        if (_titreEnvironnement.IsMatch(minuscules))
        {
            return Section.Environnement;
        }

        return _titreAutre.IsMatch(minuscules) ? Section.Autre : null;
    }

    /// <summary>Marque explicite de la ligne, sinon règle de la section (voir la remarque de la classe).</summary>
    private static bool DeterminerImportance(string minuscules, Section section)
    {
        if (_marqueSouhaitee.IsMatch(minuscules))
        {
            return false;
        }

        if (_marqueObligatoire.IsMatch(minuscules))
        {
            return true;
        }

        return section is Section.Obligatoire or Section.Autre;
    }

    /// <summary>Mentions d'années de la ligne : (position, nombre), valeurs hors de 0 à 30 ignorées.</summary>
    private static List<(int Position, int Annees)> TrouverAnnees(string minuscules)
    {
        var mentions = new List<(int Position, int Annees)>();
        var couvertes = new List<(int Debut, int Fin)>();

        foreach (Match intervalle in _anneesIntervalle.Matches(minuscules))
        {
            couvertes.Add((intervalle.Index, intervalle.Index + intervalle.Length));
            Ajouter(intervalle);
        }

        foreach (Match simple in _anneesSimples.Matches(minuscules))
        {
            if (!couvertes.Any(c => simple.Index >= c.Debut && simple.Index < c.Fin))
            {
                Ajouter(simple);
            }
        }

        return mentions;

        void Ajouter(Match correspondance)
        {
            if (int.TryParse(correspondance.Groups[1].Value, NumberStyles.None, CultureInfo.InvariantCulture, out var annees)
                && annees is >= 0 and <= AnneesMax)
            {
                mentions.Add((correspondance.Index, annees));
            }
        }
    }

    /// <summary>
    /// Segments de la ligne séparés par « , », « ; », « / », « et », « and », « ou », « or » :
    /// (début, fin exclue). Dans « 5 ans en C# et 2 ans en WPF », C# et WPF sont dans deux segments.
    /// </summary>
    private static List<(int Debut, int Fin)> DecouperSegments(string minuscules)
    {
        var segments = new List<(int Debut, int Fin)>();
        var debut = 0;
        foreach (Match separateur in _separateursSegments.Matches(minuscules))
        {
            segments.Add((debut, separateur.Index));
            debut = separateur.Index + separateur.Length;
        }

        segments.Add((debut, minuscules.Length));
        return segments;
    }

    /// <summary>
    /// Années associées à la compétence : la mention la plus proche dans le même segment, sinon la plus proche
    /// sur la ligne (« 5+ years with C#, WPF » : WPF reçoit aussi 5) ; <c>null</c> s'il n'y en a aucune.
    /// </summary>
    private static int? AnneesLesPlusProches(
        List<(int Position, int Annees)> mentions,
        List<(int Debut, int Fin)> segments,
        int position)
    {
        if (mentions.Count == 0)
        {
            return null;
        }

        var segment = segments.FirstOrDefault(s => position >= s.Debut && position < s.Fin);
        var dansLeSegment = mentions
            .Where(m => m.Position >= segment.Debut && m.Position < segment.Fin)
            .ToList();
        var candidates = dansLeSegment.Count > 0 ? dansLeSegment : mentions;

        return candidates.MinBy(m => Math.Abs(m.Position - position)).Annees;
    }

    private static int? Maximum(int? a, int? b) =>
        a is null ? b : b is null ? a : Math.Max(a.Value, b.Value);

    /// <summary>Entrée du dictionnaire : nom canonique et variantes.</summary>
    private static (string Nom, string[] Variantes) C(string nom, params string[] variantes) => (nom, variantes);

    /// <summary>
    /// Construit l'expression d'une compétence : une variante ne doit pas être collée à une lettre, un chiffre
    /// ou un symbole de nom technique (« # », « + », « . » avant ; « # », « + » après).
    /// </summary>
    private static Regex CreerExpression(string[] variantes)
    {
        var alternatives = variantes.Select(v => v.StartsWith("re:", StringComparison.Ordinal)
            ? v[3..]
            : Regex.Escape(RetirerDiacritiques(v)));

        return new Regex(
            $@"(?<![\w#+.])(?:{string.Join('|', alternatives)})(?![\w#+])",
            OptionsInsensibles);
    }

    /// <summary>Retire les accents (décomposition FormD, puis retrait des marques non espaçantes).</summary>
    private static string RetirerDiacritiques(string texte)
    {
        var decompose = texte.Normalize(NormalizationForm.FormD);
        var resultat = new StringBuilder(decompose.Length);

        foreach (var caractere in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere) != UnicodeCategory.NonSpacingMark)
            {
                resultat.Append(caractere);
            }
        }

        return resultat.ToString().Normalize(NormalizationForm.FormC);
    }
}
