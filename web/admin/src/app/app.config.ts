import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  ApplicationConfig,
  inject,
  provideAppInitializer,
  provideBrowserGlobalErrorListeners,
  provideZonelessChangeDetection,
} from '@angular/core';
import {
  RouteReuseStrategy,
  TitleStrategy,
  provideRouter,
  withComponentInputBinding,
  withRouterConfig,
} from '@angular/router';

import { routes } from './app.routes';
import { authInterceptor } from './core/auth/auth.interceptor';
import { AuthService } from './core/auth/auth.service';
import { LanguageService } from './core/i18n/language.service';
import { AppTitleStrategy } from './core/i18n/title.strategy';
import { RealtimeService } from './core/realtime/realtime.service';
import { DialogFocusRestorer } from './core/routing/dialog-focus';
import { ScrollRegions } from './core/routing/scroll-regions';
import { MenuNavigationReuseStrategy } from './core/routing/menu-navigation';
import { subscriptionInterceptor } from './core/subscription/subscription-status.service';
import { ThemeService } from './core/theme/theme.service';

/**
 * A hanging refresh call must never keep the app from starting: after this wait the app starts signed out, but the
 * call itself is not cancelled; if it still succeeds the user leaves the login page (DEC-447).
 */
const RESTORE_TIMEOUT_MS = 5000;

export const appConfig: ApplicationConfig = {
  providers: [
    provideBrowserGlobalErrorListeners(),
    provideZonelessChangeDetection(),
    // A menu click on the open page navigates again and recreates the page (MenuNavigationReuseStrategy, #79).
    provideRouter(
      routes,
      withComponentInputBinding(),
      withRouterConfig({ onSameUrlNavigation: 'reload' }),
    ),
    { provide: RouteReuseStrategy, useExisting: MenuNavigationReuseStrategy },
    { provide: TitleStrategy, useClass: AppTitleStrategy },
    provideHttpClient(withInterceptors([authInterceptor, subscriptionInterceptor])),
    // Apply the theme and the language (<html lang>, P3-10) and restore the session (refresh cookie) before the first route resolves.
    // Real-time notifications follow the session from here on (P3-08).
    provideAppInitializer(() => {
      inject(ThemeService);
      inject(LanguageService);
      // Focus goes back to the control that opened a dialog, also when it was disabled meanwhile (P3-11).
      inject(DialogFocusRestorer).watch();
      // Tables that scroll sideways on a phone can be reached and scrolled with the keyboard (P3-11).
      inject(ScrollRegions).watch();
      inject(RealtimeService).connectWhileSignedIn();
      return inject(AuthService).restoreAtBoot(RESTORE_TIMEOUT_MS);
    }),
  ],
};
