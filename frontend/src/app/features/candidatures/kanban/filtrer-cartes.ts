import { ModeTravail, TypeEmploi } from '../../../core/models/enums';
import { correspond } from '../../../shared/texte';
import { CarteTableau } from './carte-tableau';

/**
 * Critères de filtrage du tableau et de la liste. Tous se combinent (ET) ; un critère vide ne filtre rien.
 * Les listes sont facultatives pour rester compatibles avec les anciens appels qui ne les fournissaient pas.
 */
export interface FiltresTableau {
  /** Recherche dans le titre du poste et le nom de l'entreprise (accents et casse ignorés). */
  recherche: string;
  /** Score minimal (inclus) ; les candidatures sans score sont alors exclues. */
  scoreMinimum: number | null;
  /** Ne garder que les candidatures dont la relance est due. */
  relanceDue: boolean;
  /** Identifiants d'entreprises (vide : toutes). */
  entreprises?: readonly string[];
  /** Types d'emploi (vide : tous). */
  typesEmploi?: readonly TypeEmploi[];
  /** Modes de travail (vide : tous). */
  modesTravail?: readonly ModeTravail[];
}

/** Filtres neutres : point de départ de la page et cible du bouton « Effacer les filtres ». */
export const FILTRES_VIDES: FiltresTableau = {
  recherche: '',
  scoreMinimum: null,
  relanceDue: false,
  entreprises: [],
  typesEmploi: [],
  modesTravail: [],
};

/**
 * Vrai dès qu'un critère restreint l'affichage. Sert à afficher « Effacer les filtres » et à distinguer
 * un tableau vraiment vide d'un tableau vidé par les filtres. Une recherche faite seulement d'espaces ne compte pas.
 */
export function filtresActifs(filtres: FiltresTableau): boolean {
  return (
    filtres.recherche.trim() !== '' ||
    filtres.scoreMinimum !== null ||
    filtres.relanceDue ||
    (filtres.entreprises?.length ?? 0) > 0 ||
    (filtres.typesEmploi?.length ?? 0) > 0 ||
    (filtres.modesTravail?.length ?? 0) > 0
  );
}

/** Vrai si la liste est vide (aucun critère) ou contient la valeur. */
function admis<T>(liste: readonly T[] | undefined, valeur: T | null | undefined): boolean {
  return !liste || liste.length === 0 || (valeur != null && liste.includes(valeur));
}

/** Applique les filtres du tableau en conservant l'ordre d'origine. */
export function filtrerCartes(cartes: readonly CarteTableau[], filtres: FiltresTableau): CarteTableau[] {
  return cartes.filter((carte) => {
    if (!correspond(filtres.recherche, carte.titreOffre, carte.nomEntreprise)) {
      return false;
    }
    if (filtres.scoreMinimum !== null && (carte.candidature.score?.valeur ?? -1) < filtres.scoreMinimum) {
      return false;
    }
    if (filtres.relanceDue && !carte.candidature.relanceEstDue) {
      return false;
    }
    return (
      admis(filtres.entreprises, carte.entrepriseId) &&
      admis(filtres.typesEmploi, carte.typeEmploi) &&
      admis(filtres.modesTravail, carte.modeTravail)
    );
  });
}
