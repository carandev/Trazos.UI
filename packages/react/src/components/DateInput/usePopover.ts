import { useEffect, useLayoutEffect, useRef, type RefObject } from 'react';

/**
 * Keeps an open popup next to its trigger, inside the viewport and over it when there is no room
 * below, and calls `onLeave` when the user clicks or moves the focus outside of both.
 * Returns the ref of the popup.
 */
export function usePopover<T extends HTMLElement>(
  trigger: RefObject<HTMLElement | null>,
  onLeave: () => void,
): RefObject<T | null> {
  const popup = useRef<T>(null);
  const leave = useRef(onLeave);
  useEffect(() => {
    leave.current = onLeave;
  });

  useLayoutEffect(() => {
    const button = trigger.current;
    const box = popup.current;
    if (button === null || box === null) return;

    const place = () => {
      const gap = 4;
      const rect = button.getBoundingClientRect();
      const height = box.offsetHeight;
      let top = rect.bottom + gap;
      if (top + height > window.innerHeight && rect.top - gap - height > 0) top = rect.top - gap - height;
      top = Math.min(Math.max(0, top), Math.max(0, window.innerHeight - height));
      const left = Math.min(Math.max(0, rect.right - box.offsetWidth), Math.max(0, window.innerWidth - box.offsetWidth));

      box.style.position = 'fixed';
      box.style.right = 'auto';
      box.style.top = `${String(top)}px`;
      box.style.left = `${String(left)}px`;
      box.style.maxHeight = `${String(Math.max(0, window.innerHeight - top - gap))}px`;

      // An ancestor with a transform (an animated modal) is the origin of fixed elements.
      const placed = box.getBoundingClientRect();
      if (placed.top !== top) box.style.top = `${String(2 * top - placed.top)}px`;
      if (placed.left !== left) box.style.left = `${String(2 * left - placed.left)}px`;
    };

    const isInside = (target: EventTarget | null) =>
      target instanceof Node && (button.contains(target) || box.contains(target));
    const onPointerDown = (event: PointerEvent) => {
      if (!isInside(event.target)) leave.current();
    };
    const onFocusOut = (event: FocusEvent) => {
      if (event.relatedTarget !== null && !isInside(event.relatedTarget)) leave.current();
    };

    place();
    document.addEventListener('pointerdown', onPointerDown, true);
    box.addEventListener('focusout', onFocusOut);
    window.addEventListener('scroll', place, true);
    window.addEventListener('resize', place);
    return () => {
      document.removeEventListener('pointerdown', onPointerDown, true);
      box.removeEventListener('focusout', onFocusOut);
      window.removeEventListener('scroll', place, true);
      window.removeEventListener('resize', place);
    };
  }, [trigger]);

  return popup;
}
