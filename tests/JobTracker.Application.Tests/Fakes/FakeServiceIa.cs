using JobTracker.Application.Abstractions.Ia;

namespace JobTracker.Application.Tests.Fakes;

/// <summary>
/// Service d'IA factice configurable : réponses fixées par le test, dernières demandes mémorisées,
/// et possibilité de simuler une panne.
/// </summary>
public sealed class FakeServiceIa : IServiceIa
{
    /// <summary>Compétences renvoyées par <see cref="ExtraireCompetencesAsync"/>.</summary>
    public List<CompetenceExtraite> CompetencesRetournees { get; } = [];

    /// <summary>Texte renvoyé par <see cref="GenererTexteAsync"/>.</summary>
    public string TexteRetourne { get; set; } = "Madame, Monsieur, voici ma lettre.";

    /// <summary>Si vrai, chaque appel lève une <see cref="ServiceIaIndisponibleException"/>.</summary>
    public bool Echouer { get; set; }

    /// <summary>Dernier texte reçu par <see cref="ExtraireCompetencesAsync"/>.</summary>
    public string? DernierTexteAnalyse { get; private set; }

    /// <summary>Dernière instruction système reçue par <see cref="GenererTexteAsync"/>.</summary>
    public string? DerniereInstructionSysteme { get; private set; }

    /// <summary>Dernière demande reçue par <see cref="GenererTexteAsync"/>.</summary>
    public string? DerniereDemande { get; private set; }

    /// <inheritdoc />
    public Task<IReadOnlyList<CompetenceExtraite>> ExtraireCompetencesAsync(
        string texte,
        CancellationToken cancellationToken = default)
    {
        DernierTexteAnalyse = texte;
        LeverSiEchec();
        return Task.FromResult<IReadOnlyList<CompetenceExtraite>>(CompetencesRetournees.ToList());
    }

    /// <inheritdoc />
    public Task<string> GenererTexteAsync(
        string instructionSysteme,
        string demande,
        CancellationToken cancellationToken = default)
    {
        DerniereInstructionSysteme = instructionSysteme;
        DerniereDemande = demande;
        LeverSiEchec();
        return Task.FromResult(TexteRetourne);
    }

    /// <summary>Lecture renvoyée par <see cref="LireDocumentDiplomeAsync"/>.</summary>
    public DocumentDiplomeLu DocumentLu { get; set; } = DocumentDiplomeLu.Vide;

    /// <summary>Type MIME reçu par le dernier appel à <see cref="LireDocumentDiplomeAsync"/>.</summary>
    public string? DernierTypeDocument { get; private set; }

    /// <inheritdoc />
    public Task<DocumentDiplomeLu> LireDocumentDiplomeAsync(
        string nomFichier,
        byte[] contenu,
        string typeContenu,
        CancellationToken cancellationToken = default)
    {
        DernierTypeDocument = typeContenu;
        LeverSiEchec();
        return Task.FromResult(DocumentLu);
    }

    private void LeverSiEchec()
    {
        if (Echouer)
        {
            throw new ServiceIaIndisponibleException("Service d'IA simulé en panne.");
        }
    }
}
