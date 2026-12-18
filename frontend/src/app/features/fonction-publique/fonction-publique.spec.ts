import { trouverPeriode } from './fonction-publique';

describe('trouverPeriode', () => {
  it('lit « Du 14 au 18 décembre 2026 » (annonce de la Sûreté du Québec)', () => {
    const texte = 'Soumets ta candidature en ligne durant la période d’inscription suivante : Du 14 au 18 décembre 2026 à 23h59';
    expect(trouverPeriode(texte)).toEqual({ debut: '2026-12-14', fin: '2026-12-18' });
  });

  it('lit une période sur deux années', () => {
    expect(trouverPeriode('Période d’inscription : du 7 décembre 2026 au 11 janvier 2027.')).toEqual({
      debut: '2026-12-07',
      fin: '2027-01-11',
    });
  });

  it('place le début l’année précédente quand la période passe le Nouvel An', () => {
    expect(trouverPeriode('du 15 décembre au 9 janvier 2027')).toEqual({ debut: '2026-12-15', fin: '2027-01-09' });
  });

  it('lit « jusqu’au … » sans date de début, et le 1er', () => {
    expect(trouverPeriode('Inscription jusqu’au 1er février 2027')).toEqual({ debut: null, fin: '2027-02-01' });
  });

  it('ne trouve rien dans un texte sans période', () => {
    expect(trouverPeriode('Être légalement autorisé à travailler au Canada.')).toBeNull();
  });
});
