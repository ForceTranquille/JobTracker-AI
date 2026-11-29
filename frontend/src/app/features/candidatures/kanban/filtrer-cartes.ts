import { correspond } from '../../../shared/texte';
import { CarteTableau } from './carte-tableau';

export interface FiltresTableau {
  /** Recherche dans le titre du poste et le nom de l'entreprise (accents et casse ignorés). */
  recherche: string;
  /** Score minimal (inclus) ; les candidatures sans score sont alors exclues. */
  scoreMinimum: number | null;
  /** Ne garder que les candidatures dont la relance est due. */
  relanceDue: boolean;
}

export const FILTRES_VIDES: FiltresTableau = { recherche: '', scoreMinimum: null, relanceDue: false };

export function filtresActifs(filtres: FiltresTableau): boolean {
  return filtres.recherche.trim() !== '' || filtres.scoreMinimum !== null || filtres.relanceDue;
}

/** Applique les filtres du Kanban en conservant l'ordre d'origine. */
export function filtrerCartes(cartes: readonly CarteTableau[], filtres: FiltresTableau): CarteTableau[] {
  return cartes.filter((carte) => {
    if (!correspond(filtres.recherche, carte.titreOffre, carte.nomEntreprise)) {
      return false;
    }
    if (filtres.scoreMinimum !== null && (carte.candidature.score?.valeur ?? -1) < filtres.scoreMinimum) {
      return false;
    }
    return !filtres.relanceDue || carte.candidature.relanceEstDue;
  });
}
