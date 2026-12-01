using System.IO.Compression;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace JobTracker.Api.Tests;

/// <summary>Gabarit Word du CV : téléversement, lecture, téléchargement, remplacement et suppression.</summary>
public sealed class GabaritCvApiTests
{
    private const string Route = "/api/profil/gabarit-cv";

    private static byte[] Docx(string texte = "{nom}")
    {
        using var flux = new MemoryStream();
        using (var archive = new ZipArchive(flux, ZipArchiveMode.Create, leaveOpen: true))
        {
            using var ecriture = new StreamWriter(archive.CreateEntry("word/document.xml").Open(), Encoding.UTF8);
            ecriture.Write($"<w:document><w:body><w:p><w:r><w:t>{texte}</w:t></w:r></w:p></w:body></w:document>");
        }

        return flux.ToArray();
    }

    private static MultipartFormDataContent Formulaire(byte[] contenu, string nomFichier)
    {
        var fichier = new ByteArrayContent(contenu);
        fichier.Headers.ContentType = new MediaTypeHeaderValue(
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document");
        return new MultipartFormDataContent { { fichier, "fichier", nomFichier } };
    }

    [Fact]
    public async Task Parcours_complet_du_gabarit()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        // Aucun gabarit au départ.
        Assert.Equal(HttpStatusCode.NoContent, (await client.GetAsync(Route)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{Route}/fichier")).StatusCode);

        // Téléversement.
        var contenu = Docx();
        var reponse = await client.PutAsync(Route, Formulaire(contenu, "Mon CV.docx"));
        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        var info = await reponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Mon CV.docx", info.GetProperty("nomFichier").GetString());
        Assert.Equal(contenu.Length, info.GetProperty("tailleOctets").GetInt32());

        // Lecture des informations et du fichier.
        var lecture = await client.GetFromJsonAsync<JsonElement>(Route);
        Assert.Equal("Mon CV.docx", lecture.GetProperty("nomFichier").GetString());

        var fichier = await client.GetAsync($"{Route}/fichier");
        Assert.Equal(HttpStatusCode.OK, fichier.StatusCode);
        Assert.Equal(
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            fichier.Content.Headers.ContentType?.MediaType);
        Assert.Equal(contenu, await fichier.Content.ReadAsByteArrayAsync());

        // Remplacement : toujours un seul gabarit, celui du dernier envoi.
        var nouveau = Docx("{titre}");
        Assert.Equal(HttpStatusCode.OK, (await client.PutAsync(Route, Formulaire(nouveau, "Nouveau.docx"))).StatusCode);
        Assert.Equal(nouveau, await client.GetByteArrayAsync($"{Route}/fichier"));
        Assert.Equal("Nouveau.docx", (await client.GetFromJsonAsync<JsonElement>(Route)).GetProperty("nomFichier").GetString());

        // Suppression (idempotente).
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(Route)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(Route)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.GetAsync(Route)).StatusCode);
    }

    [Fact]
    public async Task Un_fichier_qui_n_est_pas_un_document_word_est_refuse()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PutAsync(Route, Formulaire(Encoding.UTF8.GetBytes("pas un docx"), "CV.docx"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, reponse.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.GetAsync(Route)).StatusCode);
    }

    [Fact]
    public async Task Une_autre_extension_que_docx_est_refusee()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PutAsync(Route, Formulaire(Docx(), "CV.pdf"));

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }

    [Fact]
    public async Task Un_fichier_de_plus_de_5_mo_est_refuse()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PutAsync(Route, Formulaire(new byte[(5 * 1024 * 1024) + 1], "CV.docx"));

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
        Assert.Contains("5 Mo", await reponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Un_envoi_sans_fichier_est_refuse()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PutAsync(Route, new MultipartFormDataContent { { new StringContent("x"), "autre" } });

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }

    [Fact]
    public async Task Le_gabarit_exige_d_etre_connecte()
    {
        using var fabrique = new FabriqueApi();
        var client = fabrique.CreerClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Route)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync($"{Route}/fichier")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.PutAsync(Route, Formulaire(Docx(), "CV.docx"))).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.DeleteAsync(Route)).StatusCode);
    }
}
