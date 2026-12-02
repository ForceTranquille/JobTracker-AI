import { HttpClient } from '@angular/common/http';
import { DestroyRef, Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, map, tap } from 'rxjs';

import { contexteOptions } from '../http/contexte-http';
import { ReponseConnexion, RequeteConnexion } from '../models/api.models';

/** Clé de stockage de la session dans sessionStorage. */
export const CLE_SESSION = 'jobtracker.session';

/** URL de connexion (anonyme : l'intercepteur de jeton ne l'enrichit pas). */
export const URL_CONNEXION = '/api/auth/connexion';

/** Délai maximal accepté par setTimeout (environ 24,8 jours). */
const DELAI_MAX_MINUTERIE = 2_147_483_647;

/**
 * État d'authentification à base de signaux. Le jeton JWT est conservé dans sessionStorage
 * (effacé à la fermeture de l'onglet) ; toute lecture ou écriture est protégée par try/catch,
 * car le stockage peut être indisponible (navigation privée, stockage bloqué).
 */
@Injectable({ providedIn: 'root' })
export class ServiceAuthentification {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly session = signal<ReponseConnexion | null>(null);
  private minuterieExpiration: ReturnType<typeof setTimeout> | undefined;

  /** Jeton courant, ou null si aucune session valide. */
  readonly jeton = computed(() => this.session()?.jeton ?? null);

  /** Date d'expiration du jeton courant. */
  readonly expireLe = computed(() => {
    const session = this.session();
    return session ? new Date(session.expireLeUtc) : null;
  });

  /**
   * Vrai si un jeton non expiré est présent. Une minuterie efface la session à l'expiration,
   * ce qui fait repasser ce signal à false sans action de l'utilisateur.
   */
  readonly estConnecte = computed(() => {
    const session = this.session();
    return session !== null && !estExpiree(session);
  });

  constructor() {
    this.definirSession(lireSessionStockee());
    inject(DestroyRef).onDestroy(() => clearTimeout(this.minuterieExpiration));
  }

  /**
   * Ouvre une session : POST /api/auth/connexion puis mémorise le jeton.
   * Les erreurs sont présentées par la page de connexion (message en ligne), pas par une notification.
   */
  connexion(nomUtilisateur: string, motDePasse: string): Observable<void> {
    const requete: RequeteConnexion = { nomUtilisateur, motDePasse };
    return this.http.post<ReponseConnexion>(URL_CONNEXION, requete, { context: contexteOptions({ silencieux: true }) }).pipe(
      tap((reponse) => {
        ecrireSessionStockee(reponse);
        this.definirSession(reponse);
      }),
      map(() => undefined),
    );
  }

  /** Ferme la session et renvoie vers la page de connexion. */
  deconnexion(): void {
    this.effacerSession();
    void this.router.navigate(['/connexion']);
  }

  private effacerSession(): void {
    supprimerSessionStockee();
    this.definirSession(null);
  }

  private definirSession(session: ReponseConnexion | null): void {
    clearTimeout(this.minuterieExpiration);
    if (session === null || estExpiree(session)) {
      if (session !== null) {
        supprimerSessionStockee();
      }
      this.session.set(null);
      return;
    }
    this.session.set(session);
    // Au-delà de ~24,8 jours, setTimeout déborde et se déclencherait aussitôt, ce qui fermerait
    // une session valide : on n'arme alors aucune minuterie.
    const delai = Date.parse(session.expireLeUtc) - Date.now();
    if (delai <= DELAI_MAX_MINUTERIE) {
      this.minuterieExpiration = setTimeout(() => this.effacerSession(), delai);
    }
  }
}

function estExpiree(session: ReponseConnexion): boolean {
  const expiration = Date.parse(session.expireLeUtc);
  return Number.isNaN(expiration) || expiration <= Date.now();
}

function lireSessionStockee(): ReponseConnexion | null {
  try {
    const brut = sessionStorage.getItem(CLE_SESSION);
    if (!brut) {
      return null;
    }
    // Valeur modifiable à la main dans les outils du navigateur : on vérifie la forme avant de s'y fier.
    const valeur = JSON.parse(brut) as Partial<ReponseConnexion>;
    return typeof valeur.jeton === 'string' && typeof valeur.expireLeUtc === 'string'
      ? { jeton: valeur.jeton, expireLeUtc: valeur.expireLeUtc }
      : null;
  } catch {
    return null;
  }
}

function ecrireSessionStockee(session: ReponseConnexion): void {
  try {
    sessionStorage.setItem(CLE_SESSION, JSON.stringify(session));
  } catch {
    // Stockage indisponible : la session reste en mémoire pour l'onglet courant.
  }
}

function supprimerSessionStockee(): void {
  try {
    sessionStorage.removeItem(CLE_SESSION);
  } catch {
    // Rien à faire.
  }
}
