import { Candidature, EntrepriseRadar, OffreEmploi, OffreFonctionPublique } from '../../core/models/api.models';
import { activiteParSemaine, entonnoir, historique, lundiDe } from './rapports';

const candidature = (id: string, statut: Candidature['statut'], historiqueStatuts: [Candidature['statut'] | null, Candidature['statut'], string][], dateCandidature: string | null): Candidature =>
  ({
    id,
    offreEmploiId: 'o1',
    statut,
    dateCandidature,
    score: null,
    notes: null,
    lettreMotivation: null,
    dateRelance: null,
    estTerminee: false,
    relanceEstDue: false,
    historique: historiqueStatuts.map(([ancienStatut, nouveauStatut, survenuLeUtc]) => ({ ancienStatut, nouveauStatut, survenuLeUtc })),
    createdAtUtc: '2026-12-01T12:00:00Z',
    updatedAtUtc: null,
  }) as unknown as Candidature;

const OFFRE = { id: 'o1', titre: 'Développeur .NET', entrepriseId: 'e1' } as OffreEmploi;
const FAVORI = {
  id: 'f1',
  nom: 'Desjardins',
  evenements: [
    { id: 'ev1', etape: 'CvEnvoye', description: null, automatique: false, survenuLeUtc: '2026-12-16T15:00:00Z' },
    { id: 'ev2', etape: 'ChangementStatut', description: 'À contacter → Candidature envoyée', automatique: true, survenuLeUtc: '2026-12-16T15:00:01Z' },
  ],
} as unknown as EntrepriseRadar;
const PUBLIQUE = {
  id: 'p1',
  titre: 'Technicien en informatique',
  organisme: 'Revenu Québec',
  source: 'AlerteCourriel',
  statut: 'CandidatureEnvoyee',
  ajouteeLeUtc: '2026-12-14T15:00:00Z',
  dateCandidature: '2026-12-15',
} as OffreFonctionPublique;

describe('rapports', () => {
  const refusee = candidature('c1', 'Refusee', [
    [null, 'Brouillon', '2026-12-01T12:00:00Z'],
    ['Brouillon', 'Postulee', '2026-12-02T12:00:00Z'],
    ['Postulee', 'Entrevue', '2026-12-08T12:00:00Z'],
    ['Entrevue', 'Refusee', '2026-12-12T12:00:00Z'],
  ], '2026-12-02');
  const brouillon = candidature('c2', 'Brouillon', [[null, 'Brouillon', '2026-12-17T12:00:00Z']], null);

  it('réunit les démarches des trois volets, la plus récente d’abord, sans les changements automatiques du radar', () => {
    const demarches = historique([refusee, brouillon], [OFFRE], new Map([['e1', 'Desjardins']]), [FAVORI], [PUBLIQUE]);

    expect(demarches[0]).toMatchObject({ volet: 'candidatures', action: 'Candidature créée' });
    expect(demarches.map((d) => d.volet)).toContain('radar');
    expect(demarches.filter((d) => d.volet === 'radar')).toHaveLength(1);
    expect(demarches.find((d) => d.action === 'Candidature déposée')?.sujet).toBe('Technicien en informatique · Revenu Québec');
    expect(demarches.find((d) => d.action === 'Reçue par alerte')).toBeDefined();
    expect(demarches.find((d) => d.action === 'Entrevue')?.sujet).toBe('Développeur .NET · Desjardins');
  });

  it('compte une candidature refusée après une entrevue dans les réponses et les entrevues', () => {
    const marches = entonnoir([refusee, brouillon], [PUBLIQUE]);

    expect(marches.map((m) => m.nombre)).toEqual([2, 1, 1, 0]);
    expect(marches[1].part).toBe(50);
  });

  it('répartit les démarches par semaine, du lundi au dimanche', () => {
    expect(lundiDe(new Date(2026, 11, 20)).getDate()).toBe(14);
    expect(lundiDe(new Date(2026, 11, 14)).getDate()).toBe(14);

    const demarches = historique([refusee], [OFFRE], new Map(), [FAVORI], []);
    const semaines = activiteParSemaine(demarches, new Date(2026, 11, 17), 3);

    expect(semaines.map((s) => s.lundi)).toEqual(['2026-11-30', '2026-12-07', '2026-12-14']);
    expect(semaines[0].candidatures).toBe(2);
    expect(semaines[1].candidatures).toBe(2);
    expect(semaines[2].radar).toBe(1);
  });
});
