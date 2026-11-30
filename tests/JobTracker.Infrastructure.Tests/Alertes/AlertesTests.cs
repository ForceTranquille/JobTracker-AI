using System.Net;
using System.Text.Json;
using JobTracker.Application.Abstractions.Alertes;
using JobTracker.Domain.Enums;
using JobTracker.Infrastructure.Alertes;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace JobTracker.Infrastructure.Tests.Alertes;

public class AlertesTests
{
    private static readonly OffreAlerte Meilleure = new(
        "Développeur .NET", "Desjardins", "Montréal, QC", 92, "https://www.adzuna.ca/land/ad/1", "Adzuna", "Full stack", ModeTravail.Hybride);

    private static readonly OffreAlerte Seconde = new(
        "Développeur <Angular>", "Contoso", null, 84, "https://ca.jooble.org/desc/2", "Jooble");

    [Fact]
    public void MessageAlerte_resume_les_offres()
    {
        Assert.Equal("2 nouvelles offres à 80 % ou plus", MessageAlerte.Titre([Meilleure, Seconde], 80));
        Assert.Equal("1 nouvelle offre à 80 % ou plus : 92 %", MessageAlerte.Titre([Meilleure], 80));
        Assert.Equal("92 % · Développeur .NET · Desjardins · Montréal, QC · hybride", MessageAlerte.Ligne(Meilleure));
        Assert.Equal("84 % · Développeur <Angular> · Contoso", MessageAlerte.Ligne(Seconde));

        var texte = MessageAlerte.CorpsTexte([Meilleure, Seconde], 80);
        Assert.Contains("https://www.adzuna.ca/land/ad/1", texte);
        Assert.Contains("https://ca.jooble.org/desc/2", texte);
    }

    [Fact]
    public void MessageAlerte_encode_le_html_venu_des_sources()
    {
        var html = MessageAlerte.CorpsHtml([Seconde], 80);

        Assert.Contains("Développeur &lt;Angular&gt;", html);
        Assert.DoesNotContain("<Angular>", html);
    }

    [Fact]
    public void ConstruireCharge_ntfy_clique_vers_la_meilleure_offre_et_limite_les_boutons()
    {
        var offres = new[] { Meilleure, Seconde, Seconde with { Url = "https://x.test/3" }, Seconde with { Url = "https://x.test/4" } };

        var charge = CanalNtfy.ConstruireCharge(offres, 80, " jobtracker-rabi-secret ");

        Assert.Equal("jobtracker-rabi-secret", charge["topic"]);
        Assert.Equal("4 nouvelles offres à 80 % ou plus", charge["title"]);
        Assert.Equal(4, charge["priority"]);
        Assert.Equal(Meilleure.Url, charge["click"]);
        Assert.Equal(CanalNtfy.MaxActions, ((Dictionary<string, object>[])charge["actions"]).Length);
        Assert.Equal(4, ((string)charge["message"]).Split('\n').Length);
    }

    [Fact]
    public async Task CanalNtfy_publie_en_json_avec_le_jeton()
    {
        var gestionnaire = new GestionnaireHttpFactice(HttpStatusCode.OK);
        var client = new HttpClient(gestionnaire) { BaseAddress = new Uri("https://ntfy.sh/") };
        var canal = new CanalNtfy(client, Options.Create(new OptionsNtfy { Active = true, Sujet = "sujet", Jeton = "tk_123" }));

        await canal.EnvoyerAsync([Meilleure], 80, CancellationToken.None);

        Assert.Equal(HttpMethod.Post, gestionnaire.Methode);
        Assert.Equal(new Uri("https://ntfy.sh/"), gestionnaire.Adresse);
        Assert.Equal("Bearer tk_123", gestionnaire.Autorisation);
        using var json = JsonDocument.Parse(gestionnaire.Corps!);
        Assert.Equal("sujet", json.RootElement.GetProperty("topic").GetString());
        Assert.Equal("1 nouvelle offre à 80 % ou plus : 92 %", json.RootElement.GetProperty("title").GetString());
    }

    [Fact]
    public async Task CanalNtfy_signale_une_reponse_en_erreur()
    {
        var client = new HttpClient(new GestionnaireHttpFactice(HttpStatusCode.Forbidden)) { BaseAddress = new Uri("https://ntfy.sh/") };
        var canal = new CanalNtfy(client, Options.Create(new OptionsNtfy { Active = true, Sujet = "sujet" }));

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => canal.EnvoyerAsync([Meilleure], 80, CancellationToken.None));
        Assert.Contains("403", ex.Message);
    }

    [Fact]
    public void ConstruireMessage_courriel_a_un_sujet_et_une_version_html()
    {
        var options = new OptionsCourriel { Active = true, Hote = "smtp.test", De = "alertes@exemple.test", A = "rabi@exemple.test" };

        using var message = CanalCourriel.ConstruireMessage([Meilleure, Seconde], 80, options);

        Assert.Equal("JobTracker-AI · 2 nouvelles offres à 80 % ou plus", message.Subject);
        Assert.Equal("rabi@exemple.test", Assert.Single(message.To).Address);
        Assert.Contains("Desjardins", message.Body);
        Assert.Single(message.AlternateViews);
    }

    [Fact]
    public void Options_ne_sont_configurees_qu_avec_le_minimum()
    {
        Assert.False(new OptionsCourriel { Active = true, Hote = "smtp.test", De = "a@b.test" }.EstConfiguree);
        Assert.False(new OptionsCourriel { Hote = "smtp.test", De = "a@b.test", A = "c@d.test" }.EstConfiguree);
        Assert.True(new OptionsCourriel { Active = true, Hote = "smtp.test", De = "a@b.test", A = "c@d.test" }.EstConfiguree);
        Assert.False(new OptionsNtfy { Active = true }.EstConfiguree);
        Assert.True(new OptionsNtfy { Active = true, Sujet = "s" }.EstConfiguree);
    }

    [Fact]
    public async Task ServiceAlertes_continue_quand_un_canal_est_en_panne()
    {
        var enPanne = new CanalFactice("Courriel", echouer: true);
        var fonctionnel = new CanalFactice("ntfy", echouer: false);
        var service = new ServiceAlertes([enPanne, fonctionnel], NullLogger<ServiceAlertes>.Instance);

        var erreurs = await service.EnvoyerAsync([Meilleure], 80);

        Assert.Equal(new[] { "Courriel", "ntfy" }, service.Canaux);
        var erreur = Assert.Single(erreurs);
        Assert.StartsWith("Alerte non envoyée par Courriel", erreur);
        Assert.Equal(1, fonctionnel.Envois);
    }

    [Fact]
    public async Task ServiceAlertes_sans_canal_ou_sans_offre_n_envoie_rien()
    {
        var canal = new CanalFactice("ntfy", echouer: false);

        Assert.Empty(await new ServiceAlertes([], NullLogger<ServiceAlertes>.Instance).EnvoyerAsync([Meilleure], 80));
        Assert.Empty(await new ServiceAlertes([canal], NullLogger<ServiceAlertes>.Instance).EnvoyerAsync([], 80));
        Assert.Equal(0, canal.Envois);
    }

    private sealed class CanalFactice(string nom, bool echouer) : ICanalAlerte
    {
        public int Envois { get; private set; }

        public string Nom => nom;

        public Task EnvoyerAsync(IReadOnlyList<OffreAlerte> offres, int seuil, CancellationToken cancellationToken)
        {
            if (echouer)
            {
                throw new InvalidOperationException("serveur injoignable");
            }

            Envois++;
            return Task.CompletedTask;
        }
    }

    private sealed class GestionnaireHttpFactice(HttpStatusCode statut) : HttpMessageHandler
    {
        public HttpMethod? Methode { get; private set; }
        public Uri? Adresse { get; private set; }
        public string? Autorisation { get; private set; }
        public string? Corps { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Methode = request.Method;
            Adresse = request.RequestUri;
            Autorisation = request.Headers.Authorization?.ToString();
            Corps = request.Content is null ? null : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(statut);
        }
    }
}
