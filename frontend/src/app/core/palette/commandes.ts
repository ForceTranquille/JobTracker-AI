import { NomIcone } from '../../shared/ui/icones';
import { correspond } from '../../shared/texte';

/** Section de la palette ; le libellé est affiché tel quel comme titre de groupe. */
export type GroupeCommande = 'Actions' | 'Aller à' | 'Candidatures' | 'Offres';

/** Ordre d'affichage des groupes, fixe pour que les résultats ne sautent pas d'une frappe à l'autre. */
export const ORDRE_GROUPES: readonly GroupeCommande[] = ['Actions', 'Aller à', 'Candidatures', 'Offres'];

/** Entrée de la palette : une action, une destination ou un résultat de recherche. */
export interface Commande {
  /** Unique dans toute la palette : sert d'id DOM (« palette-<id> ») pour aria-activedescendant. */
  id: string;
  libelle: string;
  groupe: GroupeCommande;
  icone: NomIcone;
  /** Texte secondaire (entreprise, raccourci…). */
  detail?: string;
  /** Mots supplémentaires pris en compte par la recherche. */
  motsCles?: string;
  /** Appelé après la fermeture de la palette, pour que le focus soit déjà rendu au déclencheur. */
  executer: () => void;
}

/** Groupe prêt à afficher : jamais vide, les groupes sans résultat sont retirés. */
export interface GroupeAffiche {
  groupe: GroupeCommande;
  commandes: Commande[];
}

/**
 * Filtre et regroupe les commandes. Requête vide : actions et navigation seulement.
 * Sinon : toutes les commandes dont le libellé, le détail ou les mots-clés contiennent chaque mot
 * (sans tenir compte des accents ni de la casse), au plus « limite » par groupe, groupes dans l'ordre fixe.
 */
export function filtrerCommandes(commandes: readonly Commande[], requete: string, limite = 6): GroupeAffiche[] {
  const vide = requete.trim() === '';
  return ORDRE_GROUPES.map((groupe) => ({
    groupe,
    commandes: commandes
      .filter((c) => c.groupe === groupe)
      .filter((c) => (vide ? groupe === 'Actions' || groupe === 'Aller à' : correspond(requete, c.libelle, c.detail, c.motsCles)))
      .slice(0, limite),
  })).filter((g) => g.commandes.length > 0);
}
