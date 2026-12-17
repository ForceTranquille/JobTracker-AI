using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace JobTracker.Api.Tests;

/// <summary>Diplômes : fiche, pièces jointes, lecture d'un document et suppression en cascade.</summary>
public sealed class DiplomesApiTests
{
    private const string Route = "/api/profil/diplomes";
    private static readonly byte[] Pdf = "%PDF-1.7\n1 0 obj\n"u8.ToArray();

    private static MultipartFormDataContent Formulaire(byte[] contenu, string nomFichier, string? type = null)
    {
        var fichier = new ByteArrayContent(contenu);
        fichier.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        var formulaire = new MultipartFormDataContent { { fichier, "fichier", nomFichier } };
        if (type is not null)
        {
            formulaire.Add(new StringContent(type), "type");
        }

        return formulaire;
    }

    private static object Fiche(string pays = "Canada", string? equivalence = null) => new
    {
        titre = "AEC Analyste-programmeur",
        etablissement = "Collège de Bois-de-Boulogne",
        pays,
        anneeObtention = 2020,
        niveau = "Aec",
        domaine = "Informatique",
        niveauEquivalence = equivalence,
    };

    [Fact]
    public async Task Parcours_complet_d_un_diplome()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var vide = await client.GetFromJsonAsync<JsonElement>(Route);
        Assert.Equal(0, vide.GetProperty("diplomes").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, vide.GetProperty("niveauLePlusEleve").ValueKind);

        // Création.
        var creation = await client.PostAsJsonAsync(Route, Fiche());
        Assert.Equal(HttpStatusCode.Created, creation.StatusCode);
        var diplome = await creation.Content.ReadFromJsonAsync<JsonElement>();
        var id = diplome.GetProperty("id").GetGuid();
        Assert.Equal("Aec", diplome.GetProperty("niveauReconnu").GetString());
        Assert.Equal(2, diplome.GetProperty("manques").GetArrayLength());

        // Pièce jointe, puis téléchargement avec son type réel.
        var ajout = await client.PostAsync($"{Route}/{id}/pieces", Formulaire(Pdf, "AEC.pdf", "Diplome"));
        Assert.Equal(HttpStatusCode.Created, ajout.StatusCode);
        var pieceId = (await ajout.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        var fichier = await client.GetAsync($"{Route}/{id}/pieces/{pieceId}/fichier");
        Assert.Equal(HttpStatusCode.OK, fichier.StatusCode);
        Assert.Equal("application/pdf", fichier.Content.Headers.ContentType?.MediaType);
        Assert.Equal(Pdf, await fichier.Content.ReadAsByteArrayAsync());

        var dossier = await client.GetFromJsonAsync<JsonElement>(Route);
        var premier = dossier.GetProperty("diplomes")[0];
        Assert.Equal(1, premier.GetProperty("pieces").GetArrayLength());
        Assert.Equal("ReleveNotes", premier.GetProperty("manques")[0].GetString());
        Assert.Equal("Aec", dossier.GetProperty("niveauLePlusEleve").GetString());

        // Modification.
        var modification = await client.PutAsJsonAsync($"{Route}/{id}", Fiche("Maroc", "Dec"));
        Assert.Equal(HttpStatusCode.OK, modification.StatusCode);
        Assert.Equal("Dec", (await modification.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("niveauReconnu").GetString());

        // Suppression : les pièces partent avec le diplôme.
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync($"{Route}/{id}")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{Route}/{id}/pieces/{pieceId}/fichier")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.DeleteAsync($"{Route}/{id}")).StatusCode);
    }

    [Fact]
    public async Task Un_fichier_qui_n_est_ni_un_pdf_ni_une_photo_donne_un_message_clair()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();
        var id = (await (await client.PostAsJsonAsync(Route, Fiche())).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();

        var reponse = await client.PostAsync(
            $"{Route}/{id}/pieces",
            Formulaire("Ceci est un document Word renommé"u8.ToArray(), "diplome.pdf", "Diplome"));

        Assert.Equal(HttpStatusCode.UnprocessableEntity, reponse.StatusCode);
        var probleme = await reponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Contains("PDF ou une photo", probleme.GetProperty("detail").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Une_piece_sans_type_ou_sans_fichier_est_refusee()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();
        var id = (await (await client.PostAsJsonAsync(Route, Fiche())).Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("id").GetGuid();

        Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync($"{Route}/{id}/pieces", Formulaire(Pdf, "a.pdf"))).StatusCode);
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (await client.PostAsync($"{Route}/{id}/pieces", new MultipartFormDataContent { { new StringContent("Diplome"), "type" } })).StatusCode);
    }

    [Fact]
    public async Task Une_fiche_invalide_est_refusee()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PostAsJsonAsync(Route, new { titre = "", etablissement = "", pays = "", niveau = "Aec" });

        Assert.Equal(HttpStatusCode.BadRequest, reponse.StatusCode);
    }

    [Fact]
    public async Task La_lecture_d_un_document_n_enregistre_rien()
    {
        using var fabrique = new FabriqueApi();
        var client = await fabrique.CreerClientAuthentifieAsync();

        var reponse = await client.PostAsync($"{Route}/lecture", Formulaire(Pdf, "Relevé de notes.pdf"));

        Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        var lecture = await reponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("ReleveNotes", lecture.GetProperty("typePiece").GetString());
        Assert.Equal(0, (await client.GetFromJsonAsync<JsonElement>(Route)).GetProperty("diplomes").GetArrayLength());
    }

    [Fact]
    public async Task Les_diplomes_exigent_une_connexion()
    {
        using var fabrique = new FabriqueApi();
        var client = fabrique.CreerClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync(Route)).StatusCode);
    }
}
