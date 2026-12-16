// Accès à l'API JobTracker et aux réglages enregistrés dans le navigateur.
// Le mot de passe n'est jamais conservé : seul le jeton de session (JWT) l'est, jusqu'à son expiration.

const CLE_REGLAGES = 'reglages';

export const REGLAGES_PAR_DEFAUT = {
  adresseApi: 'http://localhost:5080',
  adresseApplication: 'http://localhost:4200',
  nomUtilisateur: '',
  jeton: '',
  expiration: '',
};

/** Erreur renvoyée par l'API, avec un message lisible. */
export class ErreurApi extends Error {
  constructor(message, statut) {
    super(message);
    this.statut = statut;
  }
}

export async function lireReglages() {
  const { [CLE_REGLAGES]: reglages } = await chrome.storage.local.get(CLE_REGLAGES);
  return { ...REGLAGES_PAR_DEFAUT, ...(reglages || {}) };
}

export async function enregistrerReglages(modifications) {
  const reglages = { ...(await lireReglages()), ...modifications };
  await chrome.storage.local.set({ [CLE_REGLAGES]: reglages });
  return reglages;
}

/** Adresse sans barre oblique finale, ou chaîne vide si elle n'est pas en http(s). */
export function normaliserAdresse(adresse) {
  try {
    const url = new URL(String(adresse || '').trim());
    if (url.protocol !== 'http:' && url.protocol !== 'https:') return '';
    return url.origin + url.pathname.replace(/\/+$/, '');
  } catch {
    return '';
  }
}

export function sessionValide(reglages) {
  return Boolean(reglages.jeton) && Date.parse(reglages.expiration) > Date.now() + 30_000;
}

async function appeler(reglages, chemin, options = {}) {
  let reponse;
  try {
    reponse = await fetch(`${reglages.adresseApi}${chemin}`, {
      ...options,
      headers: {
        Accept: 'application/json',
        ...(options.body ? { 'Content-Type': 'application/json' } : {}),
        ...(reglages.jeton ? { Authorization: `Bearer ${reglages.jeton}` } : {}),
      },
    });
  } catch {
    throw new ErreurApi(
      `JobTracker ne répond pas à ${reglages.adresseApi}. Vérifiez que l'application est lancée et que l'adresse est la bonne.`,
      0,
    );
  }

  const texte = await reponse.text();
  let corps = null;
  try {
    corps = texte ? JSON.parse(texte) : null;
  } catch {
    corps = null;
  }

  if (!reponse.ok) {
    const details = corps?.errors ? Object.values(corps.errors).flat().join(' ') : '';
    const message =
      reponse.status === 401 && chemin !== '/api/auth/connexion'
        ? 'Votre session a expiré. Reconnectez-vous.'
        : details || corps?.detail || corps?.title || `Erreur ${reponse.status}.`;
    throw new ErreurApi(message, reponse.status);
  }

  return corps;
}

/** Ouvre une session ; retourne { jeton, expiration }. */
export async function connecter(adresseApi, nomUtilisateur, motDePasse) {
  const corps = await appeler({ adresseApi }, '/api/auth/connexion', {
    method: 'POST',
    body: JSON.stringify({ nomUtilisateur, motDePasse }),
  });
  return { jeton: corps.jeton, expiration: corps.expireLeUtc };
}

/** Envoie l'offre ; retourne { offre, dejaCapturee, avertissement }. */
export function capturerOffre(reglages, offre) {
  return appeler(reglages, '/api/offres-suggerees/capturer', { method: 'POST', body: JSON.stringify(offre) });
}

/** Ajoute l'offre suggérée aux candidatures ; retourne { candidatureId, offreEmploiId, … }. */
export function ajouterAuxCandidatures(reglages, idOffre) {
  return appeler(reglages, `/api/offres-suggerees/${encodeURIComponent(idOffre)}/ajouter`, { method: 'POST' });
}
