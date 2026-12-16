using JobTracker.Application.Features.OffresSuggerees.CapturerOffre;

namespace JobTracker.Application.Tests.Features.OffresSuggerees;

public class UrlOffreTests
{
    [Theory]
    [InlineData("https://www.linkedin.com/jobs/view/4123456789/", "https://www.linkedin.com/jobs/view/4123456789")]
    [InlineData("https://ca.linkedin.com/jobs/view/developpeur-net-chez-contoso-4123456789?trk=public_jobs", "https://www.linkedin.com/jobs/view/4123456789")]
    [InlineData("https://www.linkedin.com/jobs/collections/recommended/?currentJobId=4123456789", "https://www.linkedin.com/jobs/view/4123456789")]
    [InlineData("https://ca.indeed.com/viewjob?jk=0A1B2C3D4E5F6071&from=serp&vjs=3", "https://ca.indeed.com/viewjob?jk=0a1b2c3d4e5f6071")]
    [InlineData("https://ca.indeed.com/jobs?q=.net&l=Montreal&vjk=0a1b2c3d4e5f6071", "https://ca.indeed.com/viewjob?jk=0a1b2c3d4e5f6071")]
    [InlineData("https://Emplois.Example.COM/offres/123/?utm_source=x&b=2&a=1#postuler", "https://emplois.example.com/offres/123?a=1&b=2")]
    [InlineData("https://boards.greenhouse.io/contoso/jobs/42?gh_src=abc", "https://boards.greenhouse.io/contoso/jobs/42")]
    [InlineData("http://localhost:8080/", "http://localhost:8080")]
    public void Normaliser_RetourneLaFormeCanonique(string url, string attendue) =>
        Assert.Equal(attendue, UrlOffre.Normaliser(url));

    [Theory]
    [InlineData("ftp://example.com/offre")]
    [InlineData("/offres/123")]
    public void Normaliser_RefuseUneAdresseNonHttp(string url) =>
        Assert.Throws<ArgumentException>(() => UrlOffre.Normaliser(url));

    [Fact]
    public void Empreinte_Fait64CaracteresEtNeDependQueDeLAdresse()
    {
        var empreinte = UrlOffre.Empreinte("https://www.linkedin.com/jobs/view/4123456789");

        Assert.Equal(64, empreinte.Length);
        Assert.Equal(empreinte, UrlOffre.Empreinte("https://www.linkedin.com/jobs/view/4123456789"));
        Assert.NotEqual(empreinte, UrlOffre.Empreinte("https://www.linkedin.com/jobs/view/4123456780"));
    }
}
