import { Injectable, inject } from '@angular/core';
import { MatSnackBar, MatSnackBarRef, TextOnlySnackBar } from '@angular/material/snack-bar';

/**
 * Notifications (« toasts ») : MatSnackBar stylée par le système de conception, annoncée par
 * LiveAnnouncer en aria-live « polite » (options par défaut dans app.config.ts).
 */
@Injectable({ providedIn: 'root' })
export class ServiceNotifications {
  private readonly snackBar = inject(MatSnackBar);

  /**
   * Confirmation d'une action réussie. Avec un bouton d'action, la notification reste 6 s au lieu
   * de 4 pour laisser le temps de l'atteindre au clavier.
   * @returns La référence, pour réagir au clic sur l'action (onAction()).
   */
  succes(message: string, action?: string): MatSnackBarRef<TextOnlySnackBar> {
    return this.snackBar.open(message, action, { panelClass: 'toast--succes', duration: action ? 6000 : 4000 });
  }

  /** Information neutre ; mêmes durées que succes(). */
  info(message: string, action?: string): MatSnackBarRef<TextOnlySnackBar> {
    return this.snackBar.open(message, action, { duration: action ? 6000 : 4000 });
  }

  /** Problème non bloquant (ex. analyse IA indisponible) : 8 s et un bouton « Fermer ». */
  avertissement(message: string): MatSnackBarRef<TextOnlySnackBar> {
    return this.snackBar.open(message, 'Fermer', { panelClass: 'toast--avertissement', duration: 8000 });
  }

  /** Erreur présentée par l'appelant lui-même ; 10 s, comme celles de l'intercepteur d'erreurs. */
  erreur(message: string): MatSnackBarRef<TextOnlySnackBar> {
    return this.snackBar.open(message, 'Fermer', { panelClass: 'toast--erreur', duration: 10000 });
  }
}
