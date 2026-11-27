import { afterEach, describe, expect, it, vi } from 'vitest';
import { readQueryParameter, subscribeToLocation, writeQueryParameter } from './query';

describe('query helpers', () => {
  afterEach(() => {
    vi.unstubAllGlobals();
    window.history.replaceState(null, '', '/');
  });

  it('does nothing without a window (server rendering)', () => {
    vi.stubGlobal('window', undefined);
    expect(readQueryParameter('tab')).toBeNull();
    expect(() => {
      writeQueryParameter('tab', 'beta');
    }).not.toThrow();
    expect(() => {
      subscribeToLocation(() => {})();
    }).not.toThrow();
  });

  it('reads a value of the query string of the URL', () => {
    window.history.replaceState(null, '', '/events?tab=alpha&filter=open#part');
    expect(readQueryParameter('tab')).toBe('alpha');
    expect(readQueryParameter('missing')).toBeNull();
  });

  it('writes a value keeping the other parameters and the hash', () => {
    window.history.replaceState(null, '', '/events?tab=alpha&filter=open#part');
    writeQueryParameter('tab', 'beta');
    expect(window.location.pathname).toBe('/events');
    expect(window.location.search).toContain('tab=beta');
    expect(window.location.search).toContain('filter=open');
    expect(window.location.hash).toBe('#part');
  });

  it('notifies when the browser goes back or forward', () => {
    const notify = vi.fn();
    const unsubscribe = subscribeToLocation(notify);
    window.dispatchEvent(new PopStateEvent('popstate'));
    expect(notify).toHaveBeenCalledTimes(1);
    unsubscribe();
    window.dispatchEvent(new PopStateEvent('popstate'));
    expect(notify).toHaveBeenCalledTimes(1);
  });
});
