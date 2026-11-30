import { Injectable, inject } from '@angular/core';
import { MatSnackBar, MatSnackBarRef, TextOnlySnackBar } from '@angular/material/snack-bar';

/**
 * Notifications (« toasts ») : MatSnackBar stylée par le système de conception, annoncée par
 * LiveAnnouncer en aria-live « polite » (options par défaut dans app.config.ts).
 */
@Injectable({ providedIn: 'root' })
export class ServiceNotifications {
  private readonly snackBar = inject(MatSnackBar);

  succes(message: string, action?: string): MatSnackBarRef<TextOnlySnackBar> {
    return this.snackBar.open(message, action, { panelClass: 'toast--succes', duration: action ? 6000 : 4000 });
  }

  info(message: string, action?: string): MatSnackBarRef<TextOnlySnackBar> {
    return this.snackBar.open(message, action, { duration: action ? 6000 : 4000 });
  }

  avertissement(message: string): MatSnackBarRef<TextOnlySnackBar> {
    return this.snackBar.open(message, 'Fermer', { panelClass: 'toast--avertissement', duration: 8000 });
  }

  erreur(message: string): MatSnackBarRef<TextOnlySnackBar> {
    return this.snackBar.open(message, 'Fermer', { panelClass: 'toast--erreur', duration: 10000 });
  }
}
