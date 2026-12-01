using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace JobTracker.Api.Tests;

/// <summary>Fabrique dont la limite de tentatives de connexion est basse, pour la vérifier.</summary>
public sealed class FabriqueApiLimiteConnexion : FabriqueApi
{
    /// <summary>Trois tentatives par minute.</summary>
    public const int Limite = 3;

    /// <inheritdoc />
    protected override int EssaisConnexionParMinute => Limite;
}

/// <summary>
/// Tests d'intégration des protections HTTP : limite des tentatives de connexion, en-têtes de sécurité,
/// politique d'autorisation fermée par défaut.
/// </summary>
public sealed class SecuriteTests(FabriqueApi fabrique) : IClassFixture<FabriqueApi>
{
    [Fact]
    public async Task Reponses_PortentLesEntetesDeSecurite()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.GetAsync("/health");

        Assert.Equal("nosniff", reponse.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("SAMEORIGIN", reponse.Headers.GetValues("X-Frame-Options").Single());
        Assert.Equal("no-referrer", reponse.Headers.GetValues("Referrer-Policy").Single());
        var csp = reponse.Headers.GetValues("Content-Security-Policy").Single();
        Assert.Contains("script-src 'self'", csp);
        Assert.Contains("object-src 'none'", csp);
    }

    [Fact]
    public async Task ErreurDAuthentification_PorteAussiLesEntetes()
    {
        var client = fabrique.CreerClient();

        var reponse = await client.GetAsync("/api/candidatures");

        Assert.Equal(HttpStatusCode.Unauthorized, reponse.StatusCode);
        Assert.True(reponse.Headers.Contains("Content-Security-Policy"));
    }

    [Fact]
    public async Task PolitiqueParDefaut_ExigeUnUtilisateurConnecte()
    {
        // Fermé par défaut : une route sans [Authorize] ne serait jamais ouverte par oubli.
        var fournisseur = fabrique.Services.GetRequiredService<IAuthorizationPolicyProvider>();

        var politique = await fournisseur.GetFallbackPolicyAsync();

        Assert.NotNull(politique);
        Assert.Contains(politique.Requirements, e => e is DenyAnonymousAuthorizationRequirement);
    }
}

/// <summary>Limite des tentatives de connexion (fabrique dédiée, pour ne pas gêner les autres tests).</summary>
public sealed class LimiteConnexionTests(FabriqueApiLimiteConnexion fabrique) : IClassFixture<FabriqueApiLimiteConnexion>
{
    [Fact]
    public async Task Connexion_AuDelaDeLaLimite_Retourne429AvecRetryAfter()
    {
        var client = fabrique.CreerClient();
        var mauvaisIdentifiants = new { nomUtilisateur = "test", motDePasse = "mauvais" };

        for (var i = 0; i < FabriqueApiLimiteConnexion.Limite; i++)
        {
            var refus = await client.PostAsJsonAsync("/api/auth/connexion", mauvaisIdentifiants);
            Assert.Equal(HttpStatusCode.Unauthorized, refus.StatusCode);
        }

        var reponse = await client.PostAsJsonAsync("/api/auth/connexion", mauvaisIdentifiants);

        Assert.Equal(HttpStatusCode.TooManyRequests, reponse.StatusCode);
        Assert.True(reponse.Headers.Contains("Retry-After"));
        Assert.Equal("application/problem+json", reponse.Content.Headers.ContentType?.MediaType);
        Assert.Contains("Trop de tentatives", await reponse.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task AutresRoutes_NeSontPasLimitees()
    {
        var client = fabrique.CreerClient();

        for (var i = 0; i < FabriqueApiLimiteConnexion.Limite * 3; i++)
        {
            var reponse = await client.GetAsync("/health");
            Assert.Equal(HttpStatusCode.OK, reponse.StatusCode);
        }
    }
}
