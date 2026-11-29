using JobTracker.Application.Abstractions.Ia;
using JobTracker.Infrastructure.Ia;

namespace JobTracker.Infrastructure.Tests.Ia;

public sealed class FakeServiceIaTests
{
    /// <summary>Offre en français, version abrégée d'une annonce de Groupe SII (titres de section, atouts).</summary>
    private const string OffreSii = """
        Développeur(se) .NET / C#
        Groupe SII Canada accompagne ses clients dans leurs projets de transformation numérique.

        Description du poste
        - Concevoir, développer et maintenir des applications web d'entreprise
        - Participer à l'analyse des besoins et aux revues de code
        - Rédiger la documentation technique

        Profil recherché
        - Baccalauréat en informatique ou l'équivalent
        - Minimum de 3 ans d'expérience en développement .NET
        - Maîtrise de la programmation orientée objet avec C#
        - Bonne connaissance de SQL Server
        - Le bilinguisme est un atout.

        Les éléments suivants seront considérés comme des atouts :
        - Angular ou React
        - Azure
        - Docker et Kubernetes
        - Expérience en méthodologie Agile

        Ce que nous offrons
        - Horaire flexible et télétravail partiel
        """;

    /// <summary>Offre en anglais, au format des annonces d'Actalent (Skills, Top Skills Details, Additional…).</summary>
    private const string OffreActalent = """
        Description:
        We are seeking a Software Developer to maintain and modernize desktop applications for a manufacturer in Laval.

        Skills:
        C#, WPF, WinForms, .NET Framework

        Top Skills Details:
        5+ years of experience with C#, WPF, WinForms

        Additional Skills & Qualifications:
        C++, SQL, Entity Framework, LINQ

        Experience Level:
        Intermediate Level
        """;

    private readonly FakeServiceIa _service = new();

    private async Task<Dictionary<string, CompetenceExtraite>> ExtraireAsync(string texte) =>
        (await _service.ExtraireCompetencesAsync(texte)).ToDictionary(c => c.Nom);

    [Fact]
    public async Task ExtraireCompetencesAsync_detecte_les_mots_cles_sans_tenir_compte_de_la_casse()
    {
        const string texte =
            "Nous cherchons un développeur c# avec 3 ans d'expérience en ANGULAR et une bonne connaissance de JavaScript.";

        var competences = await _service.ExtraireCompetencesAsync(texte);
        var noms = competences.Select(c => c.Nom).ToList();

        Assert.Contains("C#", noms);
        Assert.Contains("Angular", noms);
        Assert.Contains("JavaScript", noms);
        Assert.DoesNotContain("Java", noms);
    }

    [Fact]
    public async Task ExtraireCompetencesAsync_retourne_une_liste_vide_pour_un_texte_vide()
    {
        var competences = await _service.ExtraireCompetencesAsync("   ");

        Assert.Empty(competences);
    }

    [Fact]
    public async Task ExtraireCompetencesAsync_offre_SII_distingue_le_profil_recherche_et_les_atouts()
    {
        var competences = await ExtraireAsync(OffreSii);

        Assert.True(competences["C#"].Obligatoire);
        Assert.True(competences[".NET"].Obligatoire);
        Assert.Equal(3, competences[".NET"].AnneesMinimum);
        Assert.True(competences["SQL Server"].Obligatoire);

        foreach (var atout in new[] { "Angular", "React", "Azure", "Docker", "Kubernetes", "Agile" })
        {
            Assert.False(competences[atout].Obligatoire, $"{atout} devrait être souhaitée.");
        }

        Assert.DoesNotContain("SQL", competences.Keys);
        Assert.DoesNotContain("ASP.NET Core", competences.Keys);
    }

    [Fact]
    public async Task ExtraireCompetencesAsync_offre_Actalent_lit_les_annees_et_les_competences_additionnelles()
    {
        var competences = await ExtraireAsync(OffreActalent);

        Assert.True(competences["C#"].Obligatoire);
        Assert.Equal(5, competences["C#"].AnneesMinimum);
        Assert.True(competences["WPF"].Obligatoire);
        Assert.True(competences["WinForms"].Obligatoire);
        Assert.True(competences[".NET"].Obligatoire);

        foreach (var atout in new[] { "C++", "SQL", "Entity Framework", "LINQ" })
        {
            Assert.False(competences[atout].Obligatoire, $"{atout} devrait être souhaitée.");
            Assert.Null(competences[atout].AnneesMinimum);
        }

        Assert.DoesNotContain("SQL Server", competences.Keys);
    }

    [Theory]
    [InlineData("Expérience avec Docker (atout)")]
    [InlineData("La connaissance de Docker constitue un atout")]
    [InlineData("Docker is a plus")]
    [InlineData("Docker would be an asset")]
    [InlineData("Idéalement, une expérience avec Docker")]
    public async Task ExtraireCompetencesAsync_une_marque_sur_la_ligne_rend_la_competence_souhaitee(string ligne)
    {
        var texte = $"Exigences\n- 3 ans d'expérience en C#\n- {ligne}";

        var competences = await ExtraireAsync(texte);

        Assert.True(competences["C#"].Obligatoire);
        Assert.False(competences["Docker"].Obligatoire);
    }

    [Fact]
    public async Task ExtraireCompetencesAsync_environnement_technologique_donne_des_competences_souhaitees()
    {
        const string texte = """
            Exigences :
            - 5 ans d'expérience en C#

            Environnement technologique :
            C#, Angular, Azure DevOps, Kafka
            """;

        var competences = await ExtraireAsync(texte);

        // C# est aussi dans les exigences : obligatoire l'emporte, les années sont conservées.
        Assert.True(competences["C#"].Obligatoire);
        Assert.Equal(5, competences["C#"].AnneesMinimum);
        Assert.False(competences["Angular"].Obligatoire);
        Assert.False(competences["Azure DevOps"].Obligatoire);
        Assert.False(competences["Kafka"].Obligatoire);
        Assert.DoesNotContain("Azure", competences.Keys);
    }

    [Fact]
    public async Task ExtraireCompetencesAsync_titre_en_ligne_avec_deux_points()
    {
        const string texte = "Exigences : C#, .NET 8\nAtouts : Angular 17, Docker\nKubernetes";

        var competences = await ExtraireAsync(texte);

        Assert.True(competences["C#"].Obligatoire);
        Assert.True(competences[".NET"].Obligatoire);
        Assert.False(competences["Angular"].Obligatoire);
        Assert.False(competences["Docker"].Obligatoire);
        // La section « Atouts » se poursuit sur la ligne suivante.
        Assert.False(competences["Kubernetes"].Obligatoire);
        // Les numéros de version ne sont pas des années d'expérience.
        Assert.Null(competences["Angular"].AnneesMinimum);
        Assert.Null(competences[".NET"].AnneesMinimum);
    }

    [Fact]
    public async Task ExtraireCompetencesAsync_meme_competence_garde_le_plus_grand_nombre_d_annees()
    {
        const string texte = "Exigences\n- 2 ans en C#\n- 4 ans d'expérience en C# et .NET";

        var competences = await ExtraireAsync(texte);

        Assert.Equal(4, competences["C#"].AnneesMinimum);
        Assert.Equal(4, competences[".NET"].AnneesMinimum);
    }

    [Theory]
    [InlineData("3 à 5 ans d'expérience en Python", 3)]
    [InlineData("3+ years of Python", 3)]
    [InlineData("Python : 2 yrs minimum", 2)]
    [InlineData("Au moins 7 années en Python", 7)]
    [InlineData("Entreprise de 50 ans, équipe Python", null)]
    public async Task ExtraireCompetencesAsync_lit_les_annees_sur_la_ligne(string ligne, int? attendu)
    {
        var competences = await ExtraireAsync(ligne);

        Assert.Equal(attendu, competences["Python"].AnneesMinimum);
    }

    [Fact]
    public async Task ExtraireCompetencesAsync_plusieurs_mentions_d_annees_retient_la_plus_proche()
    {
        var competences = await ExtraireAsync("5 ans en C# et 2 ans en WPF");

        Assert.Equal(5, competences["C#"].AnneesMinimum);
        Assert.Equal(2, competences["WPF"].AnneesMinimum);
    }

    [Theory]
    [InlineData("Développement Java et JavaScript", new[] { "Java", "JavaScript" })]
    [InlineData("API ASP.NET Core et SQL Server", new[] { "ASP.NET Core", "SQL Server" })]
    [InlineData("C++, C# et .NET 8", new[] { "C++", "C#", ".NET" })]
    [InlineData("Windows Forms, K8s et EF Core", new[] { "WinForms", "Kubernetes", "Entity Framework" })]
    [InlineData("Node.js, Vue.js et Next.js", new[] { "Node.js", "Vue.js", "Next.js" })]
    [InlineData("PostgreSQL, MySQL et T-SQL", new[] { "PostgreSQL", "MySQL", "SQL Server" })]
    [InlineData("GitHub Actions, GitLab et Git", new[] { "GitHub Actions", "GitLab", "Git" })]
    [InlineData("Intégration continue et méthodes agiles", new[] { "CI/CD", "Agile" })]
    [InlineData("Expérience avec les LLM et l'IA générative", new[] { "IA générative" })]
    public async Task ExtraireCompetencesAsync_reconnait_les_variantes_et_les_noms_voisins(
        string texte,
        string[] attendus)
    {
        var competences = await _service.ExtraireCompetencesAsync(texte);

        Assert.Equal(attendus.Order(), competences.Select(c => c.Nom).Order());
    }

    [Theory]
    [InlineData("We react quickly and rest assured, the spring season is great.")]
    [InlineData("Let's go! Nous sommes une équipe dynamique.")]
    [InlineData("Javanais et C sharpie")]
    public async Task ExtraireCompetencesAsync_ignore_les_mots_ambigus(string texte)
    {
        var competences = await _service.ExtraireCompetencesAsync(texte);

        Assert.Empty(competences);
    }

    [Fact]
    public async Task ExtraireCompetencesAsync_est_deterministe_et_conserve_l_ordre_d_apparition()
    {
        var premiere = await _service.ExtraireCompetencesAsync(OffreSii);
        var seconde = await _service.ExtraireCompetencesAsync(OffreSii);

        Assert.Equal(premiere, seconde);
        Assert.Equal(".NET", premiere[0].Nom);
        Assert.Equal("C#", premiere[1].Nom);
    }

    [Fact]
    public async Task GenererTexteAsync_retourne_une_lettre_identifiee_comme_factice_et_deterministe()
    {
        var premiere = await _service.GenererTexteAsync("Instruction", "Rédige une lettre.");
        var seconde = await _service.GenererTexteAsync("Autre instruction", "Autre demande.");

        Assert.Contains("factice", premiere, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("FakeServiceIa", premiere);
        Assert.Contains("\n", premiere);
        Assert.Equal(premiere, seconde);
    }
}
