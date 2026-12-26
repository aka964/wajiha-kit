// Page text loads with its page. The entry script carries only the shared bundles (resources.ts); each page's
// src/features/site/<page>/locales/<language>.json is its own small chunk, fetched by the page's route
// (`beforeLoad: loadPageText('about', ...)`) in the page's language only. The admin loads its own text.
//
// Server-rendered text is never a raw key: the server awaits the bundle before it renders, and hands the bundles
// it used to the browser with the page (getRouter's dehydrate/hydrate), so hydration has the same text without a
// second request. A client navigation, a hover preload and the idle prefetch fetch the chunk before the page
// renders. Bundles are static public data, so the loaded ones are kept for every later instance.
import type { i18n as I18n } from 'i18next';
import type { Bundle } from '@/shared/lib/i18n/create-i18n';
import { isLocale, type Locale } from '@/shared/lib/i18n/languages';

/** One page bundle in one language; `key` is its file path (/src/features/site/about/locales/en.json). */
export type PageTextEntry = { key: string; locale: Locale; bundle: Bundle };

const PAGE_TEXT = import.meta.glob<Bundle>('/src/features/site/*/locales/*.json', {
  import: 'default',
});

/** Every page bundle loaded so far, by language: new instances (createI18n) start with them. */
const loaded = new Map<string, PageTextEntry>();
/** Which bundles each instance needed for its page: what the server sends along for hydration. */
const usedBy = new WeakMap<I18n, Map<string, PageTextEntry>>();

export function loadedPageText(): readonly PageTextEntry[] {
  return [...loaded.values()];
}

/** Adds a bundle to an instance (key by key: a page bundle never replaces a shared group). */
export function addPageText(
  i18n: I18n,
  { locale, bundle }: Pick<PageTextEntry, 'locale' | 'bundle'>,
): void {
  i18n.addResourceBundle(locale, 'translation', bundle, true, false);
}

function remember(i18n: I18n, entry: PageTextEntry): void {
  const used = usedBy.get(i18n) ?? new Map<string, PageTextEntry>();
  used.set(entry.key, entry);
  usedBy.set(i18n, used);
}

/**
 * Loads `page`'s text in `locale` into the request's instance (and every instance made later). `page` is the
 * folder under src/features/site: 'about'. Throws when the folder has no bundle for the language, so a
 * typo fails the first render instead of showing raw keys.
 */
export async function loadPageText(page: string, locale: Locale, i18n: I18n): Promise<void> {
  const key = `/src/features/site/${page}/locales/${locale}.json`;
  let entry = loaded.get(key);
  if (entry === undefined) {
    const load = PAGE_TEXT[key];
    if (load === undefined) {
      throw new Error(`i18n: ${key} does not exist (loadPageText('${page}') in a route file)`);
    }
    entry = { key, locale, bundle: await load() };
    loaded.set(key, entry);
  }
  addPageText(i18n, entry);
  remember(i18n, entry);
}

/** Bundles that arrived with the server HTML: kept, so getFixedT (head) and later instances have them too. */
export function rememberPageText(entries: readonly PageTextEntry[]): void {
  for (const entry of entries) {
    if (!loaded.has(entry.key)) {
      loaded.set(entry.key, entry);
    }
  }
}

/** The page bundles this instance used: sent with the server HTML so the browser hydrates with the same text. */
export function pageTextUsedBy(i18n: I18n): PageTextEntry[] {
  return [...(usedBy.get(i18n)?.values() ?? [])];
}

/** Every page bundle of every language, loaded at once: for tests only (src/test/setup files). */
export async function loadAllPageText(): Promise<void> {
  await Promise.all(
    Object.entries(PAGE_TEXT).map(async ([key, load]) => {
      const locale = /\/([^/]+)\.json$/.exec(key)?.[1];
      if (!loaded.has(key) && isLocale(locale)) {
        loaded.set(key, { key, locale, bundle: await load() });
      }
    }),
  );
}
