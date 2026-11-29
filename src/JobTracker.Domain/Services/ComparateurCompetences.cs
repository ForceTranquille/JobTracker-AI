using JobTracker.Domain.ValueObjects;

namespace JobTracker.Domain.Services;

/// <summary>
/// Décide si deux noms désignent la même compétence : formes normalisées identiques, ou similarité cosinus
/// des trigrammes au moins égale à <see cref="SeuilCorrespondance"/>.
/// </summary>
public static class ComparateurCompetences
{
    /// <summary>
    /// Similarité minimale pour considérer deux noms comme la même compétence
    /// (« microservice » / « microservices » ≈ 0,88 : oui ; « java » / « javascript » ≈ 0,47 : non).
    /// </summary>
    public const double SeuilCorrespondance = 0.8;

    /// <summary>
    /// Indique si les deux noms désignent la même compétence.
    /// </summary>
    public static bool Correspond(string? a, string? b) =>
        SimilariteCosinus.Calculer(a, b) >= SeuilCorrespondance;

    /// <summary>
    /// Retourne la compétence du profil qui correspond le mieux au nom demandé, si sa similarité atteint le seuil.
    /// </summary>
    /// <param name="profil">Compétences du candidat.</param>
    /// <param name="nomRequis">Nom de la compétence demandée par l'offre.</param>
    /// <returns>La meilleure correspondance, ou <c>null</c> s'il n'y en a aucune au-dessus du seuil.</returns>
    public static Competence? TrouverCorrespondance(IEnumerable<Competence> profil, string nomRequis)
    {
        ArgumentNullException.ThrowIfNull(profil);

        Competence? meilleure = null;
        var meilleureSimilarite = 0d;

        foreach (var competence in profil)
        {
            var similarite = SimilariteCosinus.Calculer(competence.Nom, nomRequis);
            if (similarite >= SeuilCorrespondance && similarite > meilleureSimilarite)
            {
                meilleure = competence;
                meilleureSimilarite = similarite;

                if (similarite >= 1)
                {
                    break;
                }
            }
        }

        return meilleure;
    }
}
