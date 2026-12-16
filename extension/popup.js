import {
  ErreurApi,
  ajouterAuxCandidatures,
  capturerOffre,
  connecter,
  enregistrerReglages,
  lireReglages,
  normaliserAdresse,
  sessionValide,
} from './api.js';

const CIRCONFERENCE_JAUGE = 2 * Math.PI * 52;
const VUES = ['vue-connexion', 'vue-capture', 'vue-vide', 'vue-resultat'];

const $ = (id) => document.getElementById(id);

let reglages = null;
let ongletId = null;
let offreLue = null;
let resultat = null;

// --- Navigation entre les vues ------------------------------------------------------------------

function afficher(vue) {
  for (const id of VUES) $(id).hidden = id !== vue;
  $('bouton-reglages').hidden = vue === 'vue-connexion';
}

function montrerErreur(id, message) {
  $(id).textContent = message || '';
  $(id).hidden = !message;
}

function afficherMessage(texte, type) {
  const element = $('resultat-etat');
  element.textContent = texte;
  element.className = `message ${type}`;
}

// --- Onglet lu --------------------------------------------------------------------------------------

/** Onglet à lire : l'onglet actif, ou celui passé dans l'adresse du popup (tests automatisés). */
async function trouverOnglet() {
  const parametre = Number(new URLSearchParams(location.search).get('tabId'));
  if (parametre) return chrome.tabs.get(parametre);
  const [onglet] = await chrome.tabs.query({ active: true, currentWindow: true });
  return onglet;
}

async function lireOffre() {
  montrerErreur('erreur-capture', '');
  let offre = null;
  try {
    const [injection] = await chrome.scripting.executeScript({ target: { tabId: ongletId }, files: ['extraction.js'] });
    offre = injection?.result ?? null;
  } catch {
    offre = null;
  }

  if (!offre || !offre.titre || !/^https?:\/\//.test(offre.url)) {
    afficher('vue-vide');
    return;
  }

  offreLue = offre;
  $('titre').value = offre.titre;
  $('nom-entreprise').value = offre.nomEntreprise;
  $('lieu').value = offre.lieu;
  $('description').value = offre.description;
  majLongueurAnnonce();
  $('methode').textContent =
    offre.methode === 'Texte sélectionné'
      ? 'Le texte sélectionné sert d’annonce. Vérifiez les champs avant l’envoi.'
      : `Champs remplis depuis ${{ 'Lecture de la page': 'la page', 'Données de la page': 'les données de la page' }[offre.methode] ?? offre.methode}. Vérifiez-les avant l’envoi.`;
  afficher('vue-capture');
  $('bouton-envoyer').focus();
}

function majLongueurAnnonce() {
  const longueur = $('description').value.trim().length;
  $('longueur-annonce').textContent = longueur
    ? `${longueur.toLocaleString('fr-CA')} caractères`
    : 'vide';
}

// --- Connexion ------------------------------------------------------------------------------------

function afficherConnexion(message) {
  $('nom-utilisateur').value = reglages.nomUtilisateur;
  $('mot-de-passe').value = '';
  $('adresse-api').value = reglages.adresseApi;
  $('adresse-application').value = reglages.adresseApplication;
  $('bouton-annuler').hidden = !sessionValide(reglages);
  montrerErreur('erreur-connexion', message);
  afficher('vue-connexion');
  (reglages.nomUtilisateur ? $('mot-de-passe') : $('nom-utilisateur')).focus();
}

/** Les adresses locales sont déjà permises ; une adresse en ligne (Azure) doit être autorisée une fois. */
async function autoriserAdresse(adresse) {
  const origines = [`${new URL(adresse).origin}/*`];
  if (await chrome.permissions.contains({ origins: origines })) return true;
  return chrome.permissions.request({ origins: origines });
}

async function seConnecter(evenement) {
  evenement.preventDefault();
  const nomUtilisateur = $('nom-utilisateur').value.trim();
  const motDePasse = $('mot-de-passe').value;
  const adresseApi = normaliserAdresse($('adresse-api').value);
  const adresseApplication = normaliserAdresse($('adresse-application').value) || adresseApi;

  if (!nomUtilisateur || !motDePasse) {
    montrerErreur('erreur-connexion', 'Entrez votre nom d’utilisateur et votre mot de passe.');
    return;
  }
  if (!adresseApi) {
    $('form-connexion').querySelector('details').open = true;
    montrerErreur('erreur-connexion', 'L’adresse de l’API doit commencer par http:// ou https://.');
    return;
  }
  if (!adresseApi.startsWith('http://localhost') && !adresseApi.startsWith('http://127.0.0.1') && adresseApi.startsWith('http://')) {
    montrerErreur('erreur-connexion', 'Une adresse en ligne doit être en https:// pour protéger votre mot de passe.');
    return;
  }

  const bouton = $('bouton-connexion');
  bouton.disabled = true;
  bouton.textContent = 'Connexion…';
  try {
    if (!(await autoriserAdresse(adresseApi))) {
      montrerErreur('erreur-connexion', 'L’extension a besoin de votre accord pour joindre cette adresse.');
      return;
    }
    const session = await connecter(adresseApi, nomUtilisateur, motDePasse);
    reglages = await enregistrerReglages({ adresseApi, adresseApplication, nomUtilisateur, ...session });
    $('mot-de-passe').value = '';
    await lireOffre();
  } catch (erreur) {
    montrerErreur('erreur-connexion', erreur.statut === 401 ? 'Nom d’utilisateur ou mot de passe incorrect.' : erreur.message);
  } finally {
    bouton.disabled = false;
    bouton.textContent = 'Se connecter';
  }
}

async function sessionExpiree(erreur) {
  reglages = await enregistrerReglages({ jeton: '', expiration: '' });
  afficherConnexion(erreur.message);
}

// --- Envoi et résultat ------------------------------------------------------------------------------

async function envoyer(evenement) {
  evenement.preventDefault();
  const titre = $('titre').value.trim();
  if (!titre) {
    montrerErreur('erreur-capture', 'Le poste est obligatoire.');
    $('titre').focus();
    return;
  }

  const bouton = $('bouton-envoyer');
  bouton.disabled = true;
  bouton.textContent = 'Analyse en cours…';
  montrerErreur('erreur-capture', '');
  try {
    resultat = await capturerOffre(reglages, {
      titre,
      url: offreLue.url,
      nomEntreprise: $('nom-entreprise').value.trim() || null,
      lieu: $('lieu').value.trim() || null,
      description: $('description').value.trim() || null,
      datePublication: offreLue.datePublication,
      salaireMin: offreLue.salaireMin,
      salaireMax: offreLue.salaireMax,
    });
    afficherResultat();
  } catch (erreur) {
    if (erreur instanceof ErreurApi && erreur.statut === 401) {
      await sessionExpiree(erreur);
    } else {
      montrerErreur('erreur-capture', erreur.message);
    }
  } finally {
    bouton.disabled = false;
    bouton.textContent = 'Envoyer à JobTracker';
  }
}

function remplirPastilles(idBloc, idListe, elements) {
  const liste = $(idListe);
  liste.replaceChildren(
    ...elements.slice(0, 8).map((texte) => {
      const li = document.createElement('li');
      li.textContent = texte;
      return li;
    }),
  );
  $(idBloc).hidden = elements.length === 0;
}

function afficherResultat() {
  const offre = resultat.offre;
  const score = offre.score?.valeur;
  const blocScore = document.querySelector('.score');
  const jauge = $('jauge-valeur');

  jauge.style.strokeDashoffset = String(CIRCONFERENCE_JAUGE);
  if (typeof score === 'number') {
    $('score-valeur').textContent = `${score} %`;
    $('score-libelle').textContent = 'correspondance';
    blocScore.dataset.niveau = score >= 80 ? 'fort' : score >= 60 ? 'moyen' : 'faible';
  } else {
    $('score-valeur').textContent = '–';
    $('score-libelle').textContent = 'sans score';
    blocScore.dataset.niveau = 'faible';
  }

  $('resultat-poste').textContent = offre.titre;
  $('resultat-entreprise').textContent = [offre.nomEntreprise, offre.lieu].filter(Boolean).join(', ');

  if (offre.statut === 'Ajoutee') {
    afficherMessage('Cette offre est déjà dans vos candidatures.', 'succes');
  } else if (resultat.dejaCapturee) {
    afficherMessage(resultat.avertissement || 'Cette offre était déjà dans vos offres suggérées.', 'avertissement');
  } else if (resultat.avertissement) {
    afficherMessage(resultat.avertissement, 'avertissement');
  } else {
    afficherMessage('Offre enregistrée dans vos offres suggérées.', 'succes');
  }

  remplirPastilles('bloc-forts', 'points-forts', offre.score?.pointsForts ?? []);
  remplirPastilles('bloc-manques', 'manques', offre.score?.manques ?? []);
  $('bouton-ajouter').hidden = offre.statut === 'Ajoutee';
  montrerErreur('erreur-resultat', '');
  afficher('vue-resultat');

  // La jauge se remplit après l'affichage (transition CSS) ; immédiate si le mouvement est réduit.
  if (typeof score === 'number') {
    requestAnimationFrame(() =>
      requestAnimationFrame(() => {
        jauge.style.strokeDashoffset = String(CIRCONFERENCE_JAUGE * (1 - Math.min(100, Math.max(0, score)) / 100));
      }),
    );
  }
  $(offre.statut === 'Ajoutee' ? 'bouton-ouvrir' : 'bouton-ajouter').focus();
}

async function ajouter() {
  const bouton = $('bouton-ajouter');
  bouton.disabled = true;
  bouton.textContent = 'Ajout…';
  montrerErreur('erreur-resultat', '');
  try {
    const ajout = await ajouterAuxCandidatures(reglages, resultat.offre.id);
    resultat.offre.statut = 'Ajoutee';
    resultat.offre.candidatureId = ajout.candidatureId;
    afficherMessage('Ajoutée à vos candidatures, au statut Brouillon.', 'succes');
    bouton.hidden = true;
    $('bouton-ouvrir').focus();
  } catch (erreur) {
    if (erreur instanceof ErreurApi && erreur.statut === 401) {
      await sessionExpiree(erreur);
    } else {
      montrerErreur('erreur-resultat', erreur.message);
    }
  } finally {
    bouton.disabled = false;
    bouton.textContent = 'Ajouter à mes candidatures';
  }
}

async function ouvrir() {
  const base = reglages.adresseApplication || reglages.adresseApi;
  const candidatureId = resultat?.offre?.candidatureId;
  const url = candidatureId ? `${base}/candidatures/${candidatureId}` : `${base}/offres-suggerees`;
  await chrome.tabs.create({ url });
  window.close();
}

// --- Démarrage ------------------------------------------------------------------------------------

async function demarrer() {
  $('form-connexion').addEventListener('submit', seConnecter);
  $('form-capture').addEventListener('submit', envoyer);
  $('description').addEventListener('input', majLongueurAnnonce);
  $('bouton-ajouter').addEventListener('click', ajouter);
  $('bouton-ouvrir').addEventListener('click', ouvrir);
  $('bouton-reglages').addEventListener('click', () => afficherConnexion());
  $('bouton-annuler').addEventListener('click', () => (offreLue ? afficher(resultat ? 'vue-resultat' : 'vue-capture') : lireOffre()));

  reglages = await lireReglages();
  const onglet = await trouverOnglet();
  ongletId = onglet?.id;
  try {
    $('entete-page').textContent = onglet?.url ? new URL(onglet.url).hostname.replace(/^www\./, '') : '';
  } catch {
    $('entete-page').textContent = '';
  }

  if (!sessionValide(reglages)) {
    afficherConnexion();
    return;
  }
  await lireOffre();
}

demarrer();
