// The shared site text (src/shared/locales, src/components/locales) is imported statically: it is in the entry
// script. Each page's own text loads with its route (page-text.ts), so the entry never carries every page.
// The admin's bundles are not here: the admin layout adds them when it loads (src/features/admin/i18n),
// so the public pages never download admin text.
import type { i18n as I18n, TFunction } from 'i18next';
import uiAr from '@/components/locales/ar.json';
import uiEn from '@/components/locales/en.json';
import { createI18n, mergeBundles, type Resources } from '@/shared/lib/i18n/create-i18n';
import { DEFAULT_LOCALE, type Locale } from '@/shared/lib/i18n/languages';
import sharedAr from '@/shared/locales/ar.json';
import sharedEn from '@/shared/locales/en.json';
import { addPageText, loadedPageText } from './page-text';

export const resources: Resources = {
  ar: {
    translation: mergeBundles(sharedAr, uiAr),
  },
  en: {
    translation: mergeBundles(sharedEn, uiEn),
  },
};

/** The per-request instance the router holds (both parts of the project use it). */
export function createSiteI18n(locale: Locale = DEFAULT_LOCALE): I18n {
  // A copy: adding a page bundle to this instance must not change the shared object.
  const instance = createI18n(structuredClone(resources), locale);
  for (const entry of loadedPageText()) {
    addPageText(instance, entry);
  }
  return instance;
}

let fixedInstance: I18n | undefined;
let fixedSynced = 0;

/**
 * A translator bound to one language, for code that runs outside React (route head()).
 * getFixedT never changes the shared instance's language, so this is safe across requests.
 */
export function getFixedT(locale: Locale): TFunction {
  fixedInstance ??= createSiteI18n();
  // Page bundles loaded since the instance was made (by any route, or with the server HTML).
  const entries = loadedPageText();
  if (entries.length !== fixedSynced) {
    for (const entry of entries) {
      addPageText(fixedInstance, entry);
    }
    fixedSynced = entries.length;
  }
  return fixedInstance.getFixedT(locale);
}
