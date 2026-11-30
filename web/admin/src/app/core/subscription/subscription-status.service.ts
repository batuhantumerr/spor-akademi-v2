import { HttpInterceptorFn } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { catchError, throwError } from 'rxjs';

import { Api } from '../../api/api';
import { apiV1SubscriptionStatusGet } from '../../api/functions';
import { SubscriptionStatusDto } from '../../api/models';
import { toProblem } from '../api/problem';
import { AuthService } from '../auth/auth.service';

const STATUS_PATH = '/api/v1/subscription/status';

/**
 * S-06 (DEC-723, DEC-731): the access state and limit alerts of the signed-in School Admin's or coach's school, for the
 * shell's banner. Reloaded on every navigation and whenever the API answers with a `Subscription.*` error; the
 * Platform Admin and signed-out users have none. A failed load keeps the last known state (the banner is advisory: the
 * API enforces the state anyway).
 */
@Injectable({ providedIn: 'root' })
export class SubscriptionStatusService {
  private readonly api = inject(Api);
  private readonly auth = inject(AuthService);

  private readonly current = signal<SubscriptionStatusDto | null>(null);
  private pending: Promise<void> | null = null;
  private session: string | null = null;

  readonly status = this.current.asReadonly();

  refresh(): Promise<void> {
    const user = this.auth.user();
    const session =
      user && (user.role === 'SchoolAdmin' || user.role === 'Coach')
        ? `${user.id}|${user.tenantId ?? ''}`
        : null;
    if (session !== this.session) {
      this.session = session;
      this.current.set(null);
      this.pending = null;
    }
    if (session === null) {
      return Promise.resolve();
    }
    this.pending ??= this.api
      .invoke(apiV1SubscriptionStatusGet)
      .then(
        (status) => {
          if (this.session === session) {
            this.current.set(status);
          }
        },
        () => undefined,
      )
      .finally(() => {
        this.pending = null;
      });
    return this.pending;
  }
}

/** Reloads the banner's state when a request is refused for the subscription's sake (DEC-731). */
export const subscriptionInterceptor: HttpInterceptorFn = (req, next) => {
  const status = inject(SubscriptionStatusService);
  return next(req).pipe(
    catchError((err: unknown) => {
      if (!req.url.includes(STATUS_PATH) && toProblem(err).code.startsWith('Subscription.')) {
        void status.refresh();
      }
      return throwError(() => err);
    }),
  );
};
