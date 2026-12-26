import { useRouter } from '@tanstack/react-router';
import { useEffect } from 'react';
import { NAV } from '@/features/site/config/nav.config';
import type { Locale } from '@/shared/lib/i18n/languages';

type IdleWindow = {
  requestIdleCallback?: (callback: () => void, options?: { timeout: number }) => number;
  cancelIdleCallback?: (id: number) => void;
  navigator: { connection?: { saveData?: boolean; effectiveType?: string } };
};

/**
 * Runs `preload` for every target once the browser is idle, so the next page a visitor is likely to open (the
 * menu) is already loaded. Nothing happens on a data-saving or 2G connection, or where the browser has no idle
 * callback (Safari): `defaultPreload: 'intent'` still loads a page when its link is hovered or touched.
 * Returns the cleanup for an effect.
 */
export function prefetchWhenIdle<T>(
  targets: readonly T[],
  preload: (target: T) => void,
  // The DOM types do not declare navigator.connection (Chromium only), hence the narrower view of window.
  win: IdleWindow = window as unknown as IdleWindow,
): () => void {
  const connection = win.navigator.connection;
  const slow = connection?.saveData === true || /(^|-)2g$/.test(connection?.effectiveType ?? '');
  if (slow || win.requestIdleCallback === undefined) {
    return () => {};
  }
  const id = win.requestIdleCallback(
    () => {
      for (const target of targets) {
        preload(target);
      }
    },
    { timeout: 5000 },
  );
  return () => win.cancelIdleCallback?.(id);
}

/** Preloads the code and data of every menu page in this language while the browser is idle. */
export function useIdlePrefetch(locale: Locale): void {
  const router = useRouter();
  useEffect(
    () =>
      prefetchWhenIdle(NAV, (item) => {
        router.preloadRoute({ to: item.to, params: { locale } }).catch(() => {
          // A failed preload costs nothing: the page loads normally when it is opened.
        });
      }),
    [router, locale],
  );
}
