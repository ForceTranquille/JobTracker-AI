import { NomIcone } from '../../shared/ui/icones';
import { correspond } from '../../shared/texte';

export type GroupeCommande = 'Actions' | 'Aller à' | 'Candidatures' | 'Offres';

export const ORDRE_GROUPES: readonly GroupeCommande[] = ['Actions', 'Aller à', 'Candidatures', 'Offres'];

export interface Commande {
  id: string;
  libelle: string;
  groupe: GroupeCommande;
  icone: NomIcone;
  /** Texte secondaire (entreprise, raccourci…). */
  detail?: string;
  /** Mots supplémentaires pris en compte par la recherche. */
  motsCles?: string;
  executer: () => void;
}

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
