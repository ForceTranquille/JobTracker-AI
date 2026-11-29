using JobTracker.Infrastructure.Ia;

namespace JobTracker.Infrastructure.Tests.Ia;

public sealed class FakeServiceIaTests
{
    private readonly FakeServiceIa _service = new();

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
