import { OffreSuggeree } from '../../core/models/api.models';

/** Offre suggérée de test (valeurs par défaut réalistes, remplaçables). */
export function offreSuggereeTest(id: string, extra: Partial<OffreSuggeree> = {}): OffreSuggeree {
  return {
    id,
    source: 'Adzuna',
    idExterne: `ext-${id}`,
    titre: `Développeur .NET ${id}`,
    nomEntreprise: 'Desjardins',
    lieu: 'Laval, QC',
    url: `https://www.adzuna.ca/land/ad/${id}`,
    extrait: 'Exigences : 3 ans d’expérience en C# et .NET. Atouts : Azure, Docker.',
    datePublication: '2026-11-28',
    salaire: { minimum: 85000, maximum: 105000, devise: 'CAD' },
    score: {
      valeur: 72,
      pointsForts: ['C# (obligatoire)', '.NET (obligatoire)'],
      manques: ['Azure (souhaitée)', 'Docker (souhaitée)'],
      calculeLeUtc: '2026-11-29T12:30:00Z',
    },
    competences: [
      { nom: 'C#', importance: 'Obligatoire', anneesMinimum: 3 },
      { nom: 'Azure', importance: 'Souhaitee', anneesMinimum: null },
    ],
    statut: 'Nouvelle',
    candidatureId: null,
    collecteeLeUtc: '2026-11-29T12:30:00Z',
    ...extra,
  };
}
