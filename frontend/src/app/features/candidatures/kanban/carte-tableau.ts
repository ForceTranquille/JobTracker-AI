import { Candidature } from '../../../core/models/api.models';
import { ModeTravail, StatutCandidature, TypeEmploi } from '../../../core/models/enums';

/** Candidature enrichie des données de l'offre et de l'entreprise (jointure côté client). */
export interface CarteTableau {
  statut: StatutCandidature;
  candidature: Candidature;
  titreOffre: string;
  nomEntreprise: string;
  /** Dernière activité : modification, sinon création (UTC ISO). */
  activiteLe: string;
  /** Champs de l'offre, utilisés par les filtres et les champs de carte (absents si l'offre est inconnue). */
  entrepriseId?: string | null;
  typeEmploi?: TypeEmploi | null;
  modeTravail?: ModeTravail | null;
}
