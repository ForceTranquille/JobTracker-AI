// Lit l'offre d'emploi affichée dans l'onglet. Injecté à la demande par le popup (chrome.scripting) :
// la valeur de la dernière expression est renvoyée au popup. Aucun accès réseau, rien n'est modifié dans la page.
//
// Ordre de lecture : 1) données structurées schema.org « JobPosting » (Jooble, Guichet-Emplois, Jobboom,
// Greenhouse, Lever, Workday, pages publiques LinkedIn…), 2) sélecteurs propres à LinkedIn et Indeed,
// 3) lecture générique (titre h1, texte sélectionné ou contenu principal).
(() => {
  const LONGUEUR_MAX_DESCRIPTION = 20000;

  const nettoyer = (texte) =>
    (texte || '')
      .replace(/\u00a0/g, ' ')
      .replace(/[ \t]+/g, ' ')
      .replace(/ *\n */g, '\n')
      .replace(/\n{3,}/g, '\n\n')
      .trim();

  const texteDe = (element) => (element ? nettoyer(element.innerText || element.textContent) : '');

  const premierTexte = (selecteurs) => {
    for (const selecteur of selecteurs) {
      const texte = texteDe(document.querySelector(selecteur));
      if (texte) return texte;
    }
    return '';
  };

  const meta = (nom) =>
    document.querySelector(`meta[property="${nom}"], meta[name="${nom}"]`)?.getAttribute('content')?.trim() || '';

  // HTML d'une annonce (JSON-LD) → texte. DOMParser crée un document inerte : aucun script ni image n'est chargé.
  const htmlEnTexte = (html) => {
    if (!html) return '';
    const balise = /<\s*(br|\/p|\/li|\/h[1-6]|\/div|\/tr)\s*\/?>/gi;
    const doc = new DOMParser().parseFromString(String(html).replace(balise, '$&\n'), 'text/html');
    doc.querySelectorAll('li').forEach((li) => li.prepend('• '));
    return nettoyer(doc.body.textContent);
  };

  const nombre = (valeur) => {
    const n = typeof valeur === 'string' ? Number(valeur.replace(/[^\d.]/g, '')) : Number(valeur);
    return Number.isFinite(n) && n > 0 ? n : null;
  };

  // --- 1. schema.org JobPosting -------------------------------------------------------------
  const lireJsonLd = () => {
    const aPlat = [];
    const parcourir = (noeud) => {
      if (!noeud || typeof noeud !== 'object') return;
      if (Array.isArray(noeud)) return noeud.forEach(parcourir);
      aPlat.push(noeud);
      if (noeud['@graph']) parcourir(noeud['@graph']);
    };
    document.querySelectorAll('script[type="application/ld+json"]').forEach((script) => {
      try {
        parcourir(JSON.parse(script.textContent));
      } catch {
        // JSON invalide sur la page : ignoré.
      }
    });

    const annonce = aPlat.find((n) => [].concat(n['@type'] || []).includes('JobPosting'));
    if (!annonce) return {};

    const organisation = [].concat(annonce.hiringOrganization || [])[0];
    const lieux = [].concat(annonce.jobLocation || [])
      .map((l) => {
        const adresse = l?.address || {};
        if (typeof adresse === 'string') return adresse;
        const pays = typeof adresse.addressCountry === 'object' ? adresse.addressCountry?.name : adresse.addressCountry;
        return [adresse.addressLocality, adresse.addressRegion, pays].filter(Boolean).join(', ');
      })
      .filter(Boolean);
    const teletravail = [].concat(annonce.jobLocationType || []).some((t) => /telecommute/i.test(t));

    let salaireMin = null;
    let salaireMax = null;
    const salaire = annonce.baseSalary?.value ?? annonce.baseSalary;
    const unite = (salaire?.unitText || annonce.baseSalary?.unitText || 'YEAR').toUpperCase();
    if (salaire && unite === 'YEAR') {
      salaireMin = nombre(salaire.minValue ?? salaire.value);
      salaireMax = nombre(salaire.maxValue ?? salaire.value);
    }

    const date = typeof annonce.datePosted === 'string' ? annonce.datePosted.slice(0, 10) : '';

    return {
      titre: nettoyer(htmlEnTexte(annonce.title)),
      nomEntreprise: nettoyer(typeof organisation === 'string' ? organisation : organisation?.name),
      lieu: teletravail ? (lieux[0] ? `${lieux[0]} (télétravail)` : 'Télétravail') : lieux[0] || '',
      description: htmlEnTexte(annonce.description),
      datePublication: /^\d{4}-\d{2}-\d{2}$/.test(date) ? date : null,
      salaireMin,
      salaireMax,
    };
  };

  // --- 2. Sites connus ----------------------------------------------------------------------
  const sites = [
    {
      nom: 'LinkedIn',
      correspond: () => /(^|\.)linkedin\.com$/.test(location.hostname),
      titre: [
        '.job-details-jobs-unified-top-card__job-title h1',
        '.job-details-jobs-unified-top-card__job-title',
        '.jobs-unified-top-card__job-title',
        'h1.top-card-layout__title',
        '.jobs-details h1',
      ],
      nomEntreprise: [
        '.job-details-jobs-unified-top-card__company-name a',
        '.job-details-jobs-unified-top-card__company-name',
        '.jobs-unified-top-card__company-name',
        'a.topcard__org-name-link',
        '.topcard__org-name-link',
      ],
      lieu: [
        '.job-details-jobs-unified-top-card__primary-description-container .tvm__text',
        '.job-details-jobs-unified-top-card__bullet',
        '.jobs-unified-top-card__bullet',
        '.topcard__flavor--bullet',
      ],
      description: [
        '#job-details',
        '.jobs-description__content .jobs-box__html-content',
        '.jobs-description-content__text',
        '.show-more-less-html__markup',
        '.description__text',
      ],
    },
    {
      nom: 'Indeed',
      correspond: () => /(^|\.)indeed\.[a-z.]+$/.test(location.hostname),
      titre: [
        '[data-testid="jobsearch-JobInfoHeader-title"]',
        'h1.jobsearch-JobInfoHeader-title',
        '.jobsearch-JobInfoHeader-title',
      ],
      nomEntreprise: [
        '[data-testid="inlineHeader-companyName"] a',
        '[data-testid="inlineHeader-companyName"]',
        '[data-company-name="true"]',
      ],
      lieu: ['[data-testid="inlineHeader-companyLocation"]', '[data-testid="job-location"]', '#jobLocationText'],
      description: ['#jobDescriptionText'],
    },
  ];

  const lireSite = () => {
    const site = sites.find((s) => s.correspond());
    if (!site) return { site: null };
    return {
      site: site.nom,
      titre: premierTexte(site.titre).replace(/\s*- job post$/i, ''),
      nomEntreprise: premierTexte(site.nomEntreprise),
      lieu: premierTexte(site.lieu).split('\n')[0],
      description: premierTexte(site.description),
    };
  };

  // --- 3. Lecture générique -----------------------------------------------------------------
  const lireGenerique = () => {
    const principal = document.querySelector('main, [role="main"], article') || document.body;
    return {
      titre: texteDe(document.querySelector('h1')) || meta('og:title') || nettoyer(document.title),
      description: texteDe(principal),
    };
  };

  const selection = nettoyer(String(window.getSelection?.() || ''));
  const jsonLd = lireJsonLd();
  const site = lireSite();
  const generique = lireGenerique();

  const choisir = (champ) => site[champ] || jsonLd[champ] || '';
  const titre = choisir('titre') || generique.titre;

  let methode = site.site || (jsonLd.titre ? 'Données de la page' : 'Lecture de la page');
  let description = site.description || jsonLd.description || generique.description;
  if (selection.length >= 80) {
    description = selection;
    methode = 'Texte sélectionné';
  }

  // Adresse canonique déclarée par la page (sans les paramètres de recherche), sauf sur LinkedIn et Indeed
  // où l'adresse de l'onglet porte l'identifiant de l'offre affichée.
  const canonique = document.querySelector('link[rel="canonical"]')?.href || '';
  const url = !site.site && /^https?:\/\//.test(canonique) ? canonique : location.href;

  return {
    titre: titre.split('\n')[0].slice(0, 300),
    nomEntreprise: choisir('nomEntreprise').split('\n')[0].slice(0, 200),
    lieu: choisir('lieu').slice(0, 200),
    description: description.slice(0, LONGUEUR_MAX_DESCRIPTION),
    url,
    datePublication: jsonLd.datePublication || null,
    salaireMin: jsonLd.salaireMin ?? null,
    salaireMax: jsonLd.salaireMax ?? null,
    methode,
  };
})();
