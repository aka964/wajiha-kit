import { describe, expect, it, vi } from 'vitest';
import { prefetchWhenIdle } from './use-idle-prefetch';

function idleWindow(connection: { saveData?: boolean; effectiveType?: string } = {}) {
  const callbacks: (() => void)[] = [];
  return {
    callbacks,
    win: {
      requestIdleCallback: vi.fn((callback: () => void) => callbacks.push(callback)),
      cancelIdleCallback: vi.fn(),
      navigator: { connection },
    },
  };
}

describe('prefetchWhenIdle', () => {
  it('preloads every target once the browser is idle, not before', () => {
    const { callbacks, win } = idleWindow();
    const preload = vi.fn();
    prefetchWhenIdle(['a', 'b'], preload, win);
    expect(preload).not.toHaveBeenCalled();
    for (const callback of callbacks) {
      callback();
    }
    expect(preload.mock.calls).toEqual([['a'], ['b']]);
  });

  it('does nothing on a data-saving or 2G connection, or without an idle callback', () => {
    for (const connection of [
      { saveData: true },
      { effectiveType: 'slow-2g' },
      { effectiveType: '2g' },
    ]) {
      const { win } = idleWindow(connection);
      prefetchWhenIdle(['a'], vi.fn(), win);
      expect(win.requestIdleCallback).not.toHaveBeenCalled();
    }
    const preload = vi.fn();
    prefetchWhenIdle(['a'], preload, { navigator: {} });
    expect(preload).not.toHaveBeenCalled();
  });

  it('cancels the idle callback on cleanup', () => {
    const { win } = idleWindow();
    prefetchWhenIdle(['a'], vi.fn(), win)();
    expect(win.cancelIdleCallback).toHaveBeenCalledWith(1);
  });
});
