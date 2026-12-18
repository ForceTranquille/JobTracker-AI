using System.Text;
using JobTracker.Application.Features.FonctionPublique;
using JobTracker.Application.Features.FonctionPublique.ImporterAlerteCourriel;
using JobTracker.Application.Tests.Fakes;
using JobTracker.Domain.Enums;

namespace JobTracker.Application.Tests.Features.FonctionPublique;

public class LecteurAlerteCourrielTests
{
    private const string Html = """
        <html><body>
        <p>Bonjour, voici les nouvelles offres qui correspondent à votre alerte :</p>
        <table>
          <tr><td><a href="https://emplois.carrieres.gouv.qc.ca/plateforme-emploi/offre/123456">Technicienne ou technicien en informatique</a><br>Revenu Québec<br>Période d'inscription : du 7 décembre 2026 au 11 janvier 2027</td></tr>
          <tr><td><a href="https://emplois.carrieres.gouv.qc.ca/plateforme-emploi/offre/654321">Analyste fonctionnelle ou analyste fonctionnel</a><br>Ministère de la Cybersécurité et du Numérique</td></tr>
          <tr><td><a href="https://emplois.carrieres.gouv.qc.ca/plateforme-emploi/offre/123456">Voir l'offre</a></td></tr>
        </table>
        <p><a href="https://emplois.carrieres.gouv.qc.ca/desabonnement">Se désabonner</a> · <a href="https://exemple-hameconnage.com/offre/999">Offre urgente !!!</a></p>
        </body></html>
        """;

    private static byte[] Octets(string texte) => Encoding.UTF8.GetBytes(texte);

    [Fact]
    public void Lit_les_offres_d_une_alerte_html_sans_doublon_ni_lien_etranger()
    {
        var offres = LecteurAlerteCourriel.Lire(Octets(Html));

        Assert.Equal(2, offres.Count);
        var technicien = offres[0];
        Assert.Equal("Technicienne ou technicien en informatique", technicien.Titre);
        Assert.Equal("Revenu Québec", technicien.Organisme);
        Assert.Equal("technicien-informatique", technicien.CodeCorps);
        Assert.Equal("123456", technicien.NumeroOffre);
        Assert.Equal(new DateOnly(2026, 12, 7), technicien.DebutInscription);
        Assert.Equal(new DateOnly(2027, 1, 11), technicien.FinInscription);
        Assert.Equal("analyste-informatique", offres[1].CodeCorps);
        Assert.Equal("Ministère de la Cybersécurité et du Numérique", offres[1].Organisme);
    }

    [Fact]
    public void Lit_les_liens_reecrits_par_Outlook_sans_accepter_un_lien_etranger_deguise()
    {
        const string html = """
            <a href="https://na01.safelinks.protection.outlook.com/?url=https%3A%2F%2Femplois.carrieres.gouv.qc.ca%2Fplateforme-emploi%2Foffre%2F123456&amp;data=05%7C02&amp;reserved=0">Technicienne ou technicien en informatique</a><br>Revenu Québec<br>
            <a href="https://na01.safelinks.protection.outlook.com/?url=https%3A%2F%2Fexemple-hameconnage.com%2Foffre%2F999&amp;data=05">Offre urgente</a>
            """;

        var offre = Assert.Single(LecteurAlerteCourriel.Lire(Octets(html)));

        Assert.Equal("https://emplois.carrieres.gouv.qc.ca/plateforme-emploi/offre/123456", offre.Url);
        Assert.Equal("Revenu Québec", offre.Organisme);
    }

    [Fact]
    public void Lit_un_courriel_eml_en_quoted_printable()
    {
        var eml = """
            From: Emplois en ligne <ne-pas-repondre@carrieres.gouv.qc.ca>
            Subject: Nouvelles offres
            MIME-Version: 1.0
            Content-Type: multipart/alternative; boundary="LIMITE"

            --LIMITE
            Content-Type: text/plain; charset=utf-8
            Content-Transfer-Encoding: quoted-printable

            Technicienne ou technicien en administration
            https://emplois.carrieres.gouv.qc.ca/plateforme-emploi/offre/777777
            Minist=C3=A8re de la Sant=C3=A9
            Date limite : 15 janvier 2027
            --LIMITE--
            """;

        var offres = LecteurAlerteCourriel.Lire(Octets(eml.Replace("\n", "\r\n", StringComparison.Ordinal)));

        var offre = Assert.Single(offres);
        Assert.Equal("Technicienne ou technicien en administration", offre.Titre);
        Assert.Equal("Ministère de la Santé", offre.Organisme);
        Assert.Equal("technicien-administration", offre.CodeCorps);
        Assert.Null(offre.DebutInscription);
        Assert.Equal(new DateOnly(2027, 1, 15), offre.FinInscription);
    }

    [Fact]
    public void Les_dates_d_une_offre_ne_debordent_pas_sur_l_offre_voisine()
    {
        var texte = string.Join('\n',
            "Technicien en informatique",
            "https://emplois.carrieres.gouv.qc.ca/plateforme-emploi/offre/111111",
            "Revenu Québec",
            "Date limite : 20 décembre 2026",
            "Analyste en informatique",
            "https://emplois.carrieres.gouv.qc.ca/plateforme-emploi/offre/222222",
            "Retraite Québec",
            "Du 1 février 2027 au 15 février 2027");

        var offres = LecteurAlerteCourriel.Lire(Octets(texte));

        Assert.Equal(2, offres.Count);
        Assert.Null(offres[0].DebutInscription);
        Assert.Equal(new DateOnly(2026, 12, 20), offres[0].FinInscription);
        Assert.Equal(new DateOnly(2027, 2, 1), offres[1].DebutInscription);
        Assert.Equal(new DateOnly(2027, 2, 15), offres[1].FinInscription);
    }

    [Fact]
    public void Un_meme_numero_avec_un_parametre_de_suivi_ne_donne_qu_une_offre()
    {
        var texte = "Technicien en informatique\nhttps://emplois.carrieres.gouv.qc.ca/offre/333333\nRevenu Québec\n"
            + "Technicien en informatique (rappel)\nhttps://emplois.carrieres.gouv.qc.ca/offre/333333?utm=alerte\nRevenu Québec";

        Assert.Single(LecteurAlerteCourriel.Lire(Octets(texte)));
    }

    [Fact]
    public void Une_page_html_en_windows_1252_garde_ses_accents()
    {
        System.Text.Encoding.RegisterProvider(System.Text.CodePagesEncodingProvider.Instance);
        var html = "<html><head><meta charset=\"windows-1252\"></head><body>"
            + "<a href=\"https://emplois.carrieres.gouv.qc.ca/offre/444444\">Technicienne en informatique</a><br>Ministère de la Santé</body></html>";

        var offre = Assert.Single(LecteurAlerteCourriel.Lire(System.Text.Encoding.GetEncoding(1252).GetBytes(html)));

        Assert.Equal("Ministère de la Santé", offre.Organisme);
    }

    [Fact]
    public void Un_texte_sans_lien_officiel_ne_donne_aucune_offre()
    {
        Assert.Empty(LecteurAlerteCourriel.Lire(Octets("Bonjour, rien de neuf aujourd'hui. https://exemple.com/offre/1")));
    }

    [Theory]
    [InlineData("Agente ou agent de secrétariat", "agent-secretariat")]
    [InlineData("Conseillère ou conseiller en intelligence artificielle", "conseiller-ia")]
    [InlineData("Préposée aux renseignements", "autre")]
    public void Devine_le_corps_d_apres_le_titre(string titre, string attendu)
    {
        Assert.Equal(attendu, LecteurAlerteCourriel.DevinerCorps(titre));
    }

    [Fact]
    public async Task Importer_deux_fois_la_meme_alerte_n_ajoute_rien_la_deuxieme_fois()
    {
        var offres = new FakeOffreFonctionPubliqueRepository();
        var evaluation = new EvaluationOffres(new FakeDiplomeRepository(), new FakeProfilRepository(), new FakeTimeProvider(new DateOnly(2026, 12, 17)));
        var handler = new ImporterAlerteCourrielCommandHandler(offres, new FakeUnitOfWork(), evaluation);

        var premier = await handler.Handle(new ImporterAlerteCourrielCommand(Octets(Html)), CancellationToken.None);
        var second = await handler.Handle(new ImporterAlerteCourrielCommand(Octets(Html)), CancellationToken.None);

        Assert.Equal(2, premier.Ajoutees.Count);
        Assert.All(premier.Ajoutees, o => Assert.Equal(SourceOffrePublique.AlerteCourriel, o.Source));
        Assert.Empty(second.Ajoutees);
        Assert.Equal(2, second.DejaPresentes);
        Assert.Equal(2, offres.Offres.Count);
    }
}
