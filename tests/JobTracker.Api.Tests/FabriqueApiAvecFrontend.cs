using Microsoft.AspNetCore.Hosting;

namespace JobTracker.Api.Tests;

/// <summary>
/// Hôte de test dont le dossier web (<c>wwwroot</c>) contient une application Angular minimale :
/// reproduit le déploiement unique (image Docker, Azure) où l'API sert aussi le frontend compilé.
/// </summary>
public sealed class FabriqueApiAvecFrontend : FabriqueApi
{
    /// <summary>Marqueur présent dans le <c>index.html</c> de test.</summary>
    public const string MarqueurIndex = "spa-de-test-jobtracker";

    /// <summary>Contenu du fichier JavaScript de test.</summary>
    public const string ContenuScript = "console.log('main de test');";

    private readonly string _racineWeb = Path.Combine(Path.GetTempPath(), $"jobtracker-wwwroot-{Guid.NewGuid():N}");

    /// <summary>Crée un dossier web temporaire avec <c>index.html</c> et un fichier JavaScript.</summary>
    public FabriqueApiAvecFrontend()
    {
        Directory.CreateDirectory(_racineWeb);
        File.WriteAllText(
            Path.Combine(_racineWeb, "index.html"),
            $"<!doctype html><html><body><app-root data-test=\"{MarqueurIndex}\"></app-root></body></html>");
        File.WriteAllText(Path.Combine(_racineWeb, "main-TEST.js"), ContenuScript);
    }

    /// <inheritdoc />
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);

        // Transmis comme argument de ligne de commande (« webroot ») : lu dès WebApplication.CreateBuilder.
        builder.UseWebRoot(_racineWeb);
    }

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
        {
            try
            {
                Directory.Delete(_racineWeb, recursive: true);
            }
            catch (IOException)
            {
                // Nettoyage au mieux : un dossier temporaire oublié n'a pas d'incidence sur les tests.
            }
            catch (UnauthorizedAccessException)
            {
                // Idem.
            }
        }
    }
}
