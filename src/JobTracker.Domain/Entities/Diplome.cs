using System.Globalization;
using System.Text;
using JobTracker.Domain.Common;
using JobTracker.Domain.Enums;

namespace JobTracker.Domain.Entities;

/// <summary>
/// Diplôme du profil : ce qu'il atteste, où et quand il a été obtenu, et son niveau dans le système québécois.
/// Les fichiers (copie du diplôme, équivalence, relevé de notes) sont des <see cref="PieceDiplome"/> rangées à part,
/// pour ne jamais être chargées avec la liste des diplômes.
/// </summary>
public sealed class Diplome : BaseEntity
{
    /// <summary>Longueur maximale du titre et de l'établissement.</summary>
    public const int LongueurMaxTexte = 200;

    /// <summary>Longueur maximale du pays.</summary>
    public const int LongueurMaxPays = 100;

    /// <summary>Première année acceptée.</summary>
    public const int AnneeMin = 1950;

    /// <summary>Dernière année acceptée (un diplôme en cours peut être daté de l'an prochain).</summary>
    public const int AnneeMax = 2100;

    /// <summary>Noms (sans accents ni casse) qui désignent un diplôme obtenu au Canada.</summary>
    private static readonly HashSet<string> _paysCanada = new(StringComparer.Ordinal)
    {
        "canada",
        "quebec",
        "qc",
    };

    /// <summary>Constructeur réservé à EF Core.</summary>
    private Diplome()
    {
    }

    /// <summary>Intitulé du diplôme (ex. « AEC Analyste-programmeur »).</summary>
    public string Titre { get; private set; } = null!;

    /// <summary>Établissement qui l'a délivré (ex. « Collège de Bois-de-Boulogne »).</summary>
    public string Etablissement { get; private set; } = null!;

    /// <summary>Pays où il a été obtenu (ex. « Canada », « Maroc »).</summary>
    public string Pays { get; private set; } = null!;

    /// <summary>Année d'obtention ; <c>null</c> si elle n'est pas connue ou si le diplôme est en cours.</summary>
    public int? AnneeObtention { get; private set; }

    /// <summary>Niveau du diplôme tel qu'il a été délivré.</summary>
    public NiveauScolaire Niveau { get; private set; }

    /// <summary>Domaine d'études (ex. « Informatique »), utile pour juger de la pertinence pour un poste.</summary>
    public string? Domaine { get; private set; }

    /// <summary>
    /// Repère scolaire québécois donné par l'évaluation comparative, pour un diplôme obtenu hors du Canada.
    /// </summary>
    public NiveauScolaire? NiveauEquivalence { get; private set; }

    /// <summary>Vrai si le diplôme a été obtenu au Canada (aucune évaluation comparative n'est alors requise).</summary>
    public bool EstObtenuAuCanada => _paysCanada.Contains(Normaliser(Pays));

    /// <summary>
    /// Niveau que reconnaît un employeur québécois : le niveau du diplôme s'il a été obtenu au Canada, sinon le
    /// repère de l'évaluation comparative (<c>null</c> tant qu'il n'est pas saisi).
    /// </summary>
    public NiveauScolaire? NiveauReconnu => EstObtenuAuCanada ? Niveau : NiveauEquivalence;

    /// <summary>Crée un diplôme validé.</summary>
    /// <exception cref="DomainException">Si un champ obligatoire est vide, trop long, ou si l'année est hors limites.</exception>
    public static Diplome Creer(
        string titre,
        string etablissement,
        string pays,
        int? anneeObtention,
        NiveauScolaire niveau,
        string? domaine = null,
        NiveauScolaire? niveauEquivalence = null)
    {
        var diplome = new Diplome();
        diplome.Appliquer(titre, etablissement, pays, anneeObtention, niveau, domaine, niveauEquivalence);
        return diplome;
    }

    /// <summary>Remplace toutes les informations du diplôme (mêmes règles qu'à la création).</summary>
    /// <exception cref="DomainException">Si une valeur n'est pas valide ; le diplôme reste alors inchangé.</exception>
    public void Modifier(
        string titre,
        string etablissement,
        string pays,
        int? anneeObtention,
        NiveauScolaire niveau,
        string? domaine,
        NiveauScolaire? niveauEquivalence)
    {
        Appliquer(titre, etablissement, pays, anneeObtention, niveau, domaine, niveauEquivalence);
        MarquerModifie();
    }

    /// <summary>
    /// Ce qui manque au dossier, selon les pièces déjà jointes : la copie du diplôme, puis, pour un diplôme
    /// étranger, l'évaluation comparative et son repère, et enfin le relevé de notes.
    /// </summary>
    /// <param name="typesPieces">Types des pièces jointes à ce diplôme (doublons permis).</param>
    public IReadOnlyList<ManqueDossierDiplome> Manques(IEnumerable<TypePieceDiplome> typesPieces)
    {
        ArgumentNullException.ThrowIfNull(typesPieces);
        var presents = typesPieces.ToHashSet();
        var manques = new List<ManqueDossierDiplome>();

        if (!presents.Contains(TypePieceDiplome.Diplome))
        {
            manques.Add(ManqueDossierDiplome.PieceDiplome);
        }

        if (!EstObtenuAuCanada)
        {
            if (!presents.Contains(TypePieceDiplome.Equivalence))
            {
                manques.Add(ManqueDossierDiplome.Equivalence);
            }

            if (NiveauEquivalence is null)
            {
                manques.Add(ManqueDossierDiplome.NiveauEquivalence);
            }
        }

        if (!presents.Contains(TypePieceDiplome.ReleveNotes))
        {
            manques.Add(ManqueDossierDiplome.ReleveNotes);
        }

        return manques;
    }

    private void Appliquer(
        string titre,
        string etablissement,
        string pays,
        int? anneeObtention,
        NiveauScolaire niveau,
        string? domaine,
        NiveauScolaire? niveauEquivalence)
    {
        var titreValide = Guard.AgainstNullOrWhiteSpace(titre, nameof(Titre), LongueurMaxTexte);
        var etablissementValide = Guard.AgainstNullOrWhiteSpace(etablissement, nameof(Etablissement), LongueurMaxTexte);
        var paysValide = Guard.AgainstNullOrWhiteSpace(pays, nameof(Pays), LongueurMaxPays);
        var domaineValide = Guard.Optionnel(domaine, nameof(Domaine), LongueurMaxTexte);

        if (anneeObtention is { } annee && (annee < AnneeMin || annee > AnneeMax))
        {
            throw new DomainException($"L'année d'obtention doit être comprise entre {AnneeMin} et {AnneeMax}.");
        }

        if (!Enum.IsDefined(niveau))
        {
            throw new DomainException("Le niveau du diplôme n'est pas reconnu.");
        }

        if (niveauEquivalence is { } equivalence && !Enum.IsDefined(equivalence))
        {
            throw new DomainException("Le niveau d'équivalence n'est pas reconnu.");
        }

        Titre = titreValide;
        Etablissement = etablissementValide;
        Pays = paysValide;
        AnneeObtention = anneeObtention;
        Niveau = niveau;
        Domaine = domaineValide;

        // Au Canada, l'équivalence n'a pas de sens : on l'efface pour ne pas garder une valeur trompeuse.
        NiveauEquivalence = _paysCanada.Contains(Normaliser(paysValide)) ? null : niveauEquivalence;
    }

    /// <summary>Minuscules, sans accents ni espaces superflus, pour comparer des noms de pays saisis à la main.</summary>
    private static string Normaliser(string? texte)
    {
        if (string.IsNullOrWhiteSpace(texte))
        {
            return string.Empty;
        }

        var decompose = texte.Trim().Normalize(NormalizationForm.FormD);
        var resultat = new StringBuilder(decompose.Length);
        foreach (var c in decompose)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            {
                resultat.Append(char.ToLowerInvariant(c));
            }
        }

        return resultat.ToString().Normalize(NormalizationForm.FormC);
    }
}
