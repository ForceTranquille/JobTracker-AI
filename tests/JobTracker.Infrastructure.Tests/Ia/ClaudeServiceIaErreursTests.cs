using System.Net;
using System.Text;
using JobTracker.Application.Abstractions.Ia;
using JobTracker.Infrastructure.Ia;
using Microsoft.Extensions.Options;

namespace JobTracker.Infrastructure.Tests.Ia;

/// <summary>
/// Messages d'erreur de <see cref="ClaudeServiceIa"/> quand l'API Anthropic répond par un code d'erreur :
/// type et message du fournisseur repris (tronqués), jamais la clé d'API.
/// </summary>
public sealed class ClaudeServiceIaErreursTests
{
    private const string CleApiTest = "cle-api-de-test-ne-doit-jamais-apparaitre";

    private const string CorpsSoldeInsuffisant =
        """{"type":"error","error":{"type":"invalid_request_error","message":"Your credit balance is too low to access the Anthropic API."}}""";

    [Fact]
    public void DecrireErreurApi_reprend_le_code_le_type_et_le_message_du_fournisseur()
    {
        var message = ClaudeServiceIa.DecrireErreurApi(400, CorpsSoldeInsuffisant);

        Assert.Equal(
            "L'API Claude a refusé la requête (HTTP 400, invalid_request_error). "
            + "Message de Claude : Your credit balance is too low to access the Anthropic API.",
            message);
    }

    [Fact]
    public void DecrireErreurApi_ajoute_la_precision_francaise_des_codes_courants()
    {
        const string corps = """{"type":"error","error":{"type":"authentication_error","message":"invalid x-api-key"}}""";

        var message = ClaudeServiceIa.DecrireErreurApi(401, corps);

        Assert.Equal(
            "L'API Claude a refusé la requête (HTTP 401, authentication_error) : clé d'API invalide. "
            + "Message de Claude : invalid x-api-key",
            message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("<html><body>502 Bad Gateway</body></html>")]
    [InlineData("""{"message":"format inattendu"}""")]
    [InlineData("""{"error":"texte au lieu d'un objet"}""")]
    [InlineData("[1, 2, 3]")]
    public void DecrireErreurApi_se_limite_au_code_si_le_corps_est_inexploitable(string? corps)
    {
        var message = ClaudeServiceIa.DecrireErreurApi(503, corps);

        Assert.Equal("L'API Claude a répondu par une erreur (HTTP 503) : erreur du service, réessayez plus tard.", message);
    }

    [Fact]
    public void LireErreurApi_tronque_le_message_et_retire_les_caracteres_de_controle()
    {
        var suite = new string('a', 1000);
        // « \n » est ici l'échappement JSON d'un retour à la ligne (chaîne brute : pas d'échappement C#).
        var corps = """{"error":{"type":"invalid_request_error","message":"ligne 1\nligne 2 """ + suite + "\"}}";

        var (type, message) = ClaudeServiceIa.LireErreurApi(corps);

        Assert.Equal("invalid_request_error", type);
        Assert.NotNull(message);
        Assert.StartsWith("ligne 1 ligne 2 ", message);
        Assert.DoesNotContain("\n", message);
        Assert.EndsWith("…", message);
        Assert.Equal(ClaudeServiceIa.LongueurMaxMessageFournisseur + 1, message.Length);
    }

    [Fact]
    public async Task GenererTexteAsync_erreur_http_leve_une_exception_avec_le_message_du_fournisseur_sans_la_cle()
    {
        var service = CreerService(HttpStatusCode.BadRequest, CorpsSoldeInsuffisant);

        var exception = await Assert.ThrowsAsync<ServiceIaIndisponibleException>(
            () => service.GenererTexteAsync("Instruction", "Demande"));

        Assert.Contains("HTTP 400, invalid_request_error", exception.Message);
        Assert.Contains("Your credit balance is too low", exception.Message);
        Assert.DoesNotContain(CleApiTest, exception.Message);
        Assert.DoesNotContain("x-api-key", exception.Message);
    }

    private static ClaudeServiceIa CreerService(HttpStatusCode code, string corps)
    {
        var client = new HttpClient(new GestionnaireReponseFixe(code, corps))
        {
            BaseAddress = new Uri("https://api.anthropic.test/"),
        };

        var options = Options.Create(new OptionsIa
        {
            Fournisseur = OptionsIa.FournisseurClaude,
            CleApi = CleApiTest,
        });

        return new ClaudeServiceIa(client, options);
    }

    /// <summary>Gestionnaire HTTP de test : renvoie toujours la même réponse, sans appel réseau.</summary>
    private sealed class GestionnaireReponseFixe(HttpStatusCode code, string corps) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(code)
            {
                Content = new StringContent(corps, Encoding.UTF8, "application/json"),
            });
    }
}
