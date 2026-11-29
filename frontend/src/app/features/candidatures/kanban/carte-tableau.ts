import { Candidature } from '../../../core/models/api.models';
import { StatutCandidature } from '../../../core/models/enums';

/** Candidature enrichie des noms de l'offre et de l'entreprise (jointure côté client). */
export interface CarteTableau {
  statut: StatutCandidature;
  candidature: Candidature;
  titreOffre: string;
  nomEntreprise: string;
  /** Dernière activité : modification, sinon création (UTC ISO). */
  activiteLe: string;
}
