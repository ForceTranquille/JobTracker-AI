using FluentValidation;
using JobTracker.Application.Common.Behaviors;
using JobTracker.Application.Common.Exceptions;
using JobTracker.Application.Features.Entreprises.CreerEntreprise;
using JobTracker.Application.Tests.Fakes;

namespace JobTracker.Application.Tests.Common.Behaviors;

public class ValidationBehaviorTests
{
    private static ValidationBehavior<CreerEntrepriseCommand, Guid> CreerBehavior() =>
        new(new IValidator<CreerEntrepriseCommand>[] { new CreerEntrepriseCommandValidator() });

    [Fact]
    public async Task Handle_CommandeInvalide_LanceValidationApplicationExceptionSansAppelerNext()
    {
        var nextAppele = false;
        var next = DelegueSuivant.Creer(() =>
        {
            nextAppele = true;
            return Task.FromResult(Guid.NewGuid());
        });
        var commande = new CreerEntrepriseCommand(Nom: "", SiteWeb: "pas-une-url");

        var exception = await Assert.ThrowsAsync<ValidationApplicationException>(
            () => CreerBehavior().Handle(commande, next, CancellationToken.None));

        Assert.False(nextAppele);
        Assert.True(exception.Erreurs.ContainsKey(nameof(CreerEntrepriseCommand.Nom)));
        Assert.True(exception.Erreurs.ContainsKey(nameof(CreerEntrepriseCommand.SiteWeb)));
        Assert.Contains("Le nom de l'entreprise est obligatoire.", exception.Erreurs[nameof(CreerEntrepriseCommand.Nom)]);
    }

    [Fact]
    public async Task Handle_CommandeValide_AppelleNextEtRetourneSaReponse()
    {
        var attendu = Guid.NewGuid();
        var next = DelegueSuivant.Creer(() => Task.FromResult(attendu));
        var commande = new CreerEntrepriseCommand("Hydro-Québec", "Montréal", "Énergie", "https://www.hydroquebec.com");

        var resultat = await CreerBehavior().Handle(commande, next, CancellationToken.None);

        Assert.Equal(attendu, resultat);
    }

    [Fact]
    public async Task Handle_AucunValidateur_AppelleNext()
    {
        var behavior = new ValidationBehavior<CreerEntrepriseCommand, Guid>([]);
        var attendu = Guid.NewGuid();

        var resultat = await behavior.Handle(
            new CreerEntrepriseCommand(""),
            DelegueSuivant.Creer(() => Task.FromResult(attendu)),
            CancellationToken.None);

        Assert.Equal(attendu, resultat);
    }
}
