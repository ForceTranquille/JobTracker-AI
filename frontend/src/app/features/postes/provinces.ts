/** Provinces et territoires, dans l'ordre du sélecteur (codes de l'API). */
export const PROVINCES: readonly { code: string; libelle: string }[] = [
  { code: 'QC', libelle: 'Québec' },
  { code: 'ON', libelle: 'Ontario' },
  { code: 'BC', libelle: 'Colombie-Britannique' },
  { code: 'AB', libelle: 'Alberta' },
  { code: 'MB', libelle: 'Manitoba' },
  { code: 'SK', libelle: 'Saskatchewan' },
  { code: 'NS', libelle: 'Nouvelle-Écosse' },
  { code: 'NB', libelle: 'Nouveau-Brunswick' },
  { code: 'NL', libelle: 'Terre-Neuve-et-Labrador' },
  { code: 'PE', libelle: 'Île-du-Prince-Édouard' },
  { code: 'YT', libelle: 'Yukon' },
  { code: 'NT', libelle: 'Territoires du Nord-Ouest' },
  { code: 'NU', libelle: 'Nunavut' },
];

/** Nom de la province, ou son code s'il est inconnu. */
export function nomProvince(code: string): string {
  return PROVINCES.find((p) => p.code === code)?.libelle ?? code;
}
