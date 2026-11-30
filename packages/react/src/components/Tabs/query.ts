/**
 * The query string of the URL, as an external store of the `Tabs` component.
 * The helpers are safe on the server: without a window there is no URL to read or write.
 */

/** Reads a value of the query string of the current URL. Null when there is no window (server rendering). */
export function readQueryParameter(name: string): string | null {
  if (typeof window === 'undefined') return null;
  return new URL(window.location.href).searchParams.get(name);
}

const listeners = new Set<() => void>();

/**
 * Writes a value to the query string of the current URL: it replaces the current history entry
 * (a change does not add one) and keeps the other parameters and the hash.
 */
export function writeQueryParameter(name: string, value: string): void {
  if (typeof window === 'undefined') return;
  const url = new URL(window.location.href);
  url.searchParams.set(name, value);
  window.history.replaceState(window.history.state, '', `${url.pathname}${url.search}${url.hash}`);
  for (const listener of listeners) {
    listener();
  }
}

/** Notifies the component when the browser goes back or forward to another URL or the query is updated. */
export function subscribeToLocation(notify: () => void): () => void {
  if (typeof window === 'undefined') return () => {};
  listeners.add(notify);
  window.addEventListener('popstate', notify);
  return () => {
    listeners.delete(notify);
    window.removeEventListener('popstate', notify);
  };
}
