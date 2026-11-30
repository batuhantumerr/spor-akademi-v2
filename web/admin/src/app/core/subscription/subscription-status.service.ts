import { HttpInterceptorFn } from '@angular/common/http';
import { Injectable, inject, signal } from '@angular/core';
import { catchError, throwError } from 'rxjs';

import { Api } from '../../api/api';
import { apiV1SubscriptionStatusGet } from '../../api/functions';
import { SubscriptionStatusDto } from '../../api/models';
import { toProblem } from '../api/problem';
import { AuthService } from '../auth/auth.service';

const STATUS_PATH = '/api/v1/subscription/status';
const SUSPENDED = 'Subscription.SchoolSuspended';

/**
 * S-06 (DEC-723, DEC-731): the access state and limit alerts of the signed-in School Admin's or coach's school, for the
 * shell's banner. Reloaded on every navigation and whenever the API answers with a `Subscription.*` error; the
 * Platform Admin and signed-out users have none. A failed load keeps the last known state (the banner is advisory: the
 * API enforces the state anyway). A suspended school's status request is refused too (`Subscription.SchoolSuspended`),
 * so that answer itself marks the school suspended.
 */
@Injectable({ providedIn: 'root' })
export class SubscriptionStatusService {
  private readonly api = inject(Api);
  private readonly auth = inject(AuthService);

  private readonly current = signal<SubscriptionStatusDto | null>(null);
  private pending: Promise<void> | null = null;
  private dirty = false;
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
    if (this.pending) {
      // A load already on its way may have been answered before the state changed: load once more after it.
      this.dirty = true;
      return this.pending;
    }
    this.pending = this.load(session);
    return this.pending;
  }

  /** The API refused a request because the school is suspended (DEC-717): no status request can say so. */
  markSuspended(): void {
    if (this.session === null) {
      return;
    }
    const previous = this.current();
    this.current.set({
      hasSubscription: true,
      planName: previous?.planName ?? null,
      access: { access: 'Suspended', reason: 'Suspended', since: null, readOnlyFrom: null },
      limitAlerts: [],
    });
  }

  private async load(session: string): Promise<void> {
    try {
      do {
        this.dirty = false;
        try {
          const status = await this.api.invoke(apiV1SubscriptionStatusGet);
          if (this.session === session) {
            this.current.set(status);
          }
        } catch (err) {
          if (toProblem(err).code === SUSPENDED) {
            this.markSuspended();
          }
        }
      } while (this.dirty && this.session === session);
    } finally {
      this.pending = null;
    }
  }
}

/** Reloads the banner's state when a request is refused for the subscription's sake (DEC-731). */
export const subscriptionInterceptor: HttpInterceptorFn = (req, next) => {
  const status = inject(SubscriptionStatusService);
  return next(req).pipe(
    catchError((err: unknown) => {
      const code = toProblem(err).code;
      if (code === SUSPENDED) {
        status.markSuspended();
      } else if (!req.url.includes(STATUS_PATH) && code.startsWith('Subscription.')) {
        void status.refresh();
      }
      return throwError(() => err);
    }),
  );
};
