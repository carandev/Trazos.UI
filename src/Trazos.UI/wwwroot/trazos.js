// JavaScript behind the Trazos.UI components, loaded on demand as an ES module.

/* Reveal ------------------------------------------------------------------ */

const revealState = 'data-trazos-reveal';
const revealCallbacks = new Map();
let revealObserver = null;

function canAnimate() {
    if (typeof IntersectionObserver === 'undefined') return false;
    return !window.matchMedia('(prefers-reduced-motion: reduce)').matches;
}

function isInViewport(element) {
    const { top, bottom } = element.getBoundingClientRect();
    return top < window.innerHeight && bottom > 0;
}

export function unwatchReveal(element) {
    if (!revealCallbacks.delete(element)) return;
    if (revealObserver !== null) revealObserver.unobserve(element);
    if (revealCallbacks.size === 0) {
        if (revealObserver !== null) revealObserver.disconnect();
        revealObserver = null;
    }
}

/**
 * Hides content below the fold until it scrolls into view. Only this function hides
 * anything, so content is visible without JavaScript and content already on screen
 * does not flash. Every element shares one observer, which only exists while
 * something is waiting. Blazor does not manage the attribute, so re-renders keep it.
 */
export function watchReveal(element) {
    if (!canAnimate()) return;
    const state = element.getAttribute(revealState);
    if (state === 'visible' || (state === null && isInViewport(element))) return;
    element.setAttribute(revealState, 'pending');

    // No threshold: an element taller than the viewport might never reach one.
    if (revealObserver === null) {
        revealObserver = new IntersectionObserver((entries) => {
            for (const entry of entries) {
                if (!entry.isIntersecting) continue;
                const reveal = revealCallbacks.get(entry.target);
                unwatchReveal(entry.target);
                if (reveal) reveal();
            }
        }, { rootMargin: '0px 0px -10% 0px' });
    }
    revealCallbacks.set(element, () => element.setAttribute(revealState, 'visible'));
    revealObserver.observe(element);
}

/* Clipboard --------------------------------------------------------------- */

/** Rejects when the clipboard API is missing, as on insecure origins, or refuses. */
export async function copyText(value) {
    if (navigator.clipboard === undefined) throw new Error('Clipboard API unavailable');
    await navigator.clipboard.writeText(value);
}

/* Body -------------------------------------------------------------------- */

/** Adds or removes a class of the body, such as the scroll lock of an open drawer. */
export function setBodyClass(name, on) {
    document.body.classList.toggle(name, on === true);
}

/* Tabs -------------------------------------------------------------------- */

/**
 * Scrolls a row of tab buttons sideways so its active tab is in view, with a little room around it.
 * Only the row moves: scrollIntoView would also scroll the page to the tabs.
 */
export function scrollActiveTabIntoView(navId) {
    const nav = document.getElementById(navId);
    const tab = nav === null ? null : nav.querySelector('[role="tab"][aria-selected="true"]');
    if (tab === null) return;
    const room = 16;
    const start = tab.offsetLeft;
    const end = start + tab.offsetWidth;
    if (start - room < nav.scrollLeft) {
        nav.scrollLeft = Math.max(0, start - room);
    } else if (end + room > nav.scrollLeft + nav.clientWidth) {
        nav.scrollLeft = end + room - nav.clientWidth;
    }
}

/* Focus ------------------------------------------------------------------- */

/** Moves focus to an element, which a link intercepted by the Blazor router does not do. */
export function focusById(id) {
    const element = document.getElementById(id);
    if (element === null) return;
    if (!element.hasAttribute('tabindex')) element.setAttribute('tabindex', '-1');
    element.focus();
}

const focusTraps = new Map();
const focusableSelector =
    'a[href], button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex]:not([tabindex="-1"])';

/**
 * Moves the focus into a dialog and keeps Tab and Shift+Tab inside it, like the React useFocusTrap.
 * releaseFocus(id) removes the trap and gives the focus back to the element that had it before.
 */
export function trapFocus(id) {
    const dialog = document.getElementById(id);
    if (dialog === null || focusTraps.has(id)) return;

    const previous = document.activeElement;
    const onKeyDown = (event) => {
        if (event.key !== 'Tab') return;
        const focusable = [...dialog.querySelectorAll(focusableSelector)].filter((el) => el.offsetParent !== null || el === document.activeElement);
        if (focusable.length === 0) {
            event.preventDefault();
            dialog.focus();
            return;
        }
        const first = focusable[0];
        const last = focusable[focusable.length - 1];
        if (event.shiftKey && (document.activeElement === first || document.activeElement === dialog)) {
            event.preventDefault();
            last.focus();
        } else if (!event.shiftKey && document.activeElement === last) {
            event.preventDefault();
            first.focus();
        }
    };

    dialog.addEventListener('keydown', onKeyDown);
    focusTraps.set(id, { dialog, previous, onKeyDown });
    focusById(id);
}

export function releaseFocus(id) {
    const trap = focusTraps.get(id);
    if (trap === undefined) return;
    focusTraps.delete(id);
    trap.dialog.removeEventListener('keydown', trap.onKeyDown);
    // Only when the focus is still in the dialog or lost: a page that moved it on purpose,
    // such as a heading focused after a navigation, keeps it.
    const current = document.activeElement;
    const lost = current === null || current === document.body || trap.dialog.contains(current);
    if (lost && trap.previous instanceof HTMLElement && trap.previous.isConnected) trap.previous.focus();
}

/* Theme ------------------------------------------------------------------- */

const systemDark = '(prefers-color-scheme: dark)';
let stopWatchingTheme = null;

function isTheme(value) {
    return value === 'light' || value === 'dark';
}

function readStoredTheme(key) {
    try {
        const value = localStorage.getItem(key);
        return isTheme(value) ? value : null;
    } catch {
        return null;
    }
}

function systemTheme() {
    return window.matchMedia(systemDark).matches ? 'dark' : 'light';
}

function applyTheme(theme, colors) {
    document.documentElement.setAttribute('data-theme', theme);
    const meta = document.querySelector('meta[name="theme-color"]');
    if (meta !== null) meta.setAttribute('content', colors[theme]);
}

function currentTheme() {
    return document.documentElement.getAttribute('data-theme') === 'dark' ? 'dark' : 'light';
}

/**
 * Reports the theme to .NET whenever it changes. The data-theme attribute on <html> is
 * the source of truth, which keeps it in sync with trazos-theme.js and other tabs.
 * Returns the current theme.
 */
export function watchTheme(dotnet, key, colors) {
    if (stopWatchingTheme !== null) stopWatchingTheme();
    const root = document.documentElement;
    if (!root.hasAttribute('data-theme')) {
        const stored = readStoredTheme(key);
        applyTheme(stored !== null ? stored : systemTheme(), colors);
    }

    const observer = new MutationObserver(() => dotnet.invokeMethodAsync('OnThemeChanged', currentTheme()));
    observer.observe(root, { attributes: true, attributeFilter: ['data-theme'] });

    const media = window.matchMedia(systemDark);
    const onSystemChange = (event) => {
        if (readStoredTheme(key) === null) applyTheme(event.matches ? 'dark' : 'light', colors);
    };
    if (typeof media.addEventListener === 'function') {
        media.addEventListener('change', onSystemChange);
    } else if (typeof media.addListener === 'function') {
        media.addListener(onSystemChange);
    }

    const onStorage = (event) => {
        if (event.key === key) applyTheme(isTheme(event.newValue) ? event.newValue : systemTheme(), colors);
    };
    window.addEventListener('storage', onStorage);

    stopWatchingTheme = () => {
        observer.disconnect();
        if (typeof media.removeEventListener === 'function') {
            media.removeEventListener('change', onSystemChange);
        } else if (typeof media.removeListener === 'function') {
            media.removeListener(onSystemChange);
        }
        window.removeEventListener('storage', onStorage);
        stopWatchingTheme = null;
    };
    return currentTheme();
}

export function unwatchTheme() {
    if (stopWatchingTheme !== null) stopWatchingTheme();
}

/** Applies a theme and remembers it, so the system no longer decides. */
export function setTheme(theme, key, colors) {
    applyTheme(theme, colors);
    try {
        localStorage.setItem(key, theme);
    } catch {
        // Storage is unavailable, so the choice only lasts for this visit.
    }
}

/* Session storage -------------------------------------------------------- */

/** Reads a value of the session storage, or null when it is not there or unavailable. */
export function getSessionItem(key) {
    try {
        return sessionStorage.getItem(key);
    } catch {
        return null;
    }
}

/** Keeps a value in the session storage. It lasts until the tab is closed. */
export function setSessionItem(key, value) {
    try {
        sessionStorage.setItem(key, value);
    } catch {
        // The storage is unavailable (private mode, blocked cookies): the choice lasts this visit only.
    }
}

/* Menus ------------------------------------------------------------------ */

const menus = new Map();

/**
 * Places an open menu next to its trigger and closes it when the user clicks
 * anywhere else. The popup is fixed, so a scroll container around the table
 * does not clip it, and it opens upwards when there is no room below.
 */
export function watchMenu(trigger, popup, align, dotnet) {
    unwatchMenu(trigger);

    const place = () => {
        const rect = trigger.getBoundingClientRect();
        const width = popup.offsetWidth;
        const height = popup.offsetHeight;
        const gap = 4;
        const viewportHeight = window.innerHeight;
        const viewportWidth = window.innerWidth;

        let top = rect.bottom + gap;
        // The last row of a table has no room below: open upwards instead.
        if (top + height > viewportHeight && rect.top - gap - height > 0) {
            top = rect.top - gap - height;
        }

        let left = rect.left;
        if (align === 'end') {
            left = rect.right - width;
        }

        // The menu never leaves the viewport.
        left = Math.min(Math.max(0, left), Math.max(0, viewportWidth - width));
        top = Math.min(Math.max(0, top), Math.max(0, viewportHeight - height));

        popup.style.position = 'fixed';
        // The stylesheet aligns the end variant to the right; the measured
        // position wins, so the other side is released.
        popup.style.right = 'auto';
        popup.style.top = `${top}px`;
        popup.style.left = `${left}px`;
        popup.style.maxHeight = `${Math.max(0, viewportHeight - top - gap)}px`;

        // An ancestor with a transform (an animated modal) is the origin of fixed elements.
        const placed = popup.getBoundingClientRect();
        if (placed.top !== top) popup.style.top = `${2 * top - placed.top}px`;
        if (placed.left !== left) popup.style.left = `${2 * left - placed.left}px`;
    };

    place();

    const onPointerDown = (event) => {
        const target = event.target;
        if (target instanceof Node && (trigger.contains(target) || popup.contains(target))) return;
        dotnet.invokeMethodAsync('CloseMenu');
    };

    document.addEventListener('pointerdown', onPointerDown, true);
    window.addEventListener('scroll', place, true);
    window.addEventListener('resize', place);

    menus.set(trigger, { popup, place, onPointerDown });
}

const calendarKeys = ['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Home', 'End', 'PageUp', 'PageDown'];

/**
 * Like watchMenu, for the calendar of a date field: its navigation keys do not scroll the page,
 * and it closes when the focus leaves it. The popup leaves the page on close, with these listeners.
 */
export function watchCalendar(trigger, popup, dotnet) {
    watchMenu(trigger, popup, 'end', dotnet);
    popup.addEventListener('keydown', (event) => {
        if (calendarKeys.includes(event.key)) event.preventDefault();
    });
    popup.addEventListener('focusout', (event) => {
        const next = event.relatedTarget;
        if (next instanceof Node && !popup.contains(next) && !trigger.contains(next)) {
            dotnet.invokeMethodAsync('CloseMenu');
        }
    });
}

/** Today in the time zone of the browser, as yyyy-MM-dd. */
export function localToday() {
    const now = new Date();
    const pad = (value, length) => String(value).padStart(length, '0');
    return `${pad(now.getFullYear(), 4)}-${pad(now.getMonth() + 1, 2)}-${pad(now.getDate(), 2)}`;
}

/* Date mask --------------------------------------------------------------- */

const dateMaskAttribute = 'data-trazos-date-mask';
const isMaskField = (character) => character === 'd' || character === 'M' || character === 'y';
const isDigit = (character) => character >= '0' && character <= '9';
let dateMasksWatched = false;

/**
 * Lays digits into a date pattern such as dd/MM/yyyy, adding the separator after every complete
 * part: "27" is "27/" and "27112026" is "27/11/2026". Digits beyond the pattern are dropped.
 */
function layDigits(digits, mask) {
    let text = '';
    let next = 0;
    for (const character of mask) {
        if (isMaskField(character)) {
            if (next >= digits.length) return text;
            text += digits[next];
            next += 1;
        } else {
            text += character;
        }
    }
    return text;
}

/**
 * The text of a date field after one character was typed at its end. Digits get their separators;
 * a separator typed right after one that was added is dropped. Anything else is left as typed, so
 * text written by hand (a day of one digit, "1/5/2026") is never rewritten.
 */
export function autoSeparateDate(previous, next, mask) {
    if (next.length !== previous.length + 1 || next.slice(0, previous.length) !== previous) return next;
    const digitsOf = (text) => text.split('').filter(isDigit).join('');
    const laid = layDigits(digitsOf(previous), mask);
    // The text so far is the one the field writes (complete, or without its last separator), or
    // digits alone, typed before the script was loaded.
    const onlyDigits = previous.split('').every(isDigit);
    const written = onlyDigits || laid === previous || (laid.slice(0, previous.length) === previous && isDigit(previous[previous.length - 1]));
    if (!written) return next;
    const typed = next[next.length - 1];
    if (isDigit(typed)) return layDigits(digitsOf(next), mask);
    return previous !== '' && !isDigit(previous[previous.length - 1]) ? previous : next;
}

/** Adds the separators of the culture while a date is typed in any field with a date mask. */
export function watchDateMasks() {
    if (dateMasksWatched) return;
    dateMasksWatched = true;
    const previous = new WeakMap();
    document.addEventListener('focusin', (event) => {
        const field = event.target;
        if (field instanceof HTMLInputElement && field.hasAttribute(dateMaskAttribute)) previous.set(field, field.value);
    });
    // The field that asked for the script already has the focus.
    const active = document.activeElement;
    if (active instanceof HTMLInputElement && active.hasAttribute(dateMaskAttribute)) previous.set(active, active.value);
    document.addEventListener('input', (event) => {
        const field = event.target;
        if (!(field instanceof HTMLInputElement)) return;
        const mask = field.getAttribute(dateMaskAttribute);
        if (mask === null) return;
        const before = previous.has(field) ? previous.get(field) : '';
        const atEnd = field.selectionStart === field.value.length;
        if (event.inputType === 'insertText' && atEnd) {
            const text = autoSeparateDate(before, field.value, mask);
            if (text !== field.value) field.value = text;
        }
        previous.set(field, field.value);
    }, true);
}

/** Removes the listeners of a menu. */
export function unwatchMenu(trigger) {
    const menu = menus.get(trigger);
    if (!menu) return;
    menus.delete(trigger);
    document.removeEventListener('pointerdown', menu.onPointerDown, true);
    window.removeEventListener('scroll', menu.place, true);
    window.removeEventListener('resize', menu.place);
}

/* Site header ------------------------------------------------------------- */

const scrolledAfterPx = 12;
const siteHeaders = new Map();

/**
 * Marks the header once the page scrolled, without a .NET call per scroll event, and
 * closes the open menu on Escape, returning focus to the menu button.
 */
export function watchSiteHeader(header, dotnet) {
    const onScroll = () => header.toggleAttribute('data-trazos-scrolled', window.scrollY > scrolledAfterPx);
    const onKeyDown = (event) => {
        if (event.key !== 'Escape' || header.querySelector('.trazos-site-header-nav-open') === null) return;
        dotnet.invokeMethodAsync('CloseMenu');
        const toggle = header.querySelector('.trazos-site-header-toggle');
        if (toggle !== null) toggle.focus();
    };
    onScroll();
    window.addEventListener('scroll', onScroll, { passive: true });
    window.addEventListener('keydown', onKeyDown);
    siteHeaders.set(header, () => {
        window.removeEventListener('scroll', onScroll);
        window.removeEventListener('keydown', onKeyDown);
    });
}

export function unwatchSiteHeader(header) {
    const stop = siteHeaders.get(header);
    if (stop) stop();
    siteHeaders.delete(header);
}

/* Scroll spy -------------------------------------------------------------- */

const scrollSpies = new Map();
let nextScrollSpy = 1;

/** Reports the id of the section that crosses the middle of the viewport. Returns a handle. */
export function watchScrollSpy(dotnet, ids) {
    if (typeof IntersectionObserver === 'undefined') return 0;
    const observer = new IntersectionObserver((entries) => {
        for (const entry of entries) {
            if (entry.isIntersecting) dotnet.invokeMethodAsync('OnActiveChanged', entry.target.id);
        }
    }, { rootMargin: '-45% 0px -50% 0px' });
    for (const id of ids) {
        const section = document.getElementById(id);
        if (section !== null) observer.observe(section);
    }
    const handle = nextScrollSpy++;
    scrollSpies.set(handle, observer);
    return handle;
}

export function unwatchScrollSpy(handle) {
    const observer = scrollSpies.get(handle);
    if (observer) observer.disconnect();
    scrollSpies.delete(handle);
}

/**
 * Moves the focus to the first invalid field of a form, in page order. A field is invalid when it
 * carries aria-invalid="true" or Blazor's "invalid" class.
 */
export function focusFirstInvalid(formId) {
    const form = document.getElementById(formId);
    const invalid = form ? form.querySelector('[aria-invalid="true"], .invalid') : null;
    if (!invalid) {
        return;
    }

    const target = invalid.matches('input, select, textarea, button, [tabindex]')
        ? invalid
        : invalid.querySelector('input, select, textarea, button, [tabindex]');
    if (target) target.focus();
}

/* Clickable cards --------------------------------------------------------- */

let cardSpaceGuardRegistered = false;

/**
 * Prevents Space from scrolling the page when a clickable Card (role="button") is focused.
 * Registered once on document in capture phase; safe to call repeatedly.
 */
export function registerCardSpaceGuard() {
    if (cardSpaceGuardRegistered || typeof document === 'undefined') return;
    cardSpaceGuardRegistered = true;
    document.addEventListener(
        'keydown',
        (event) => {
            if (event.key !== ' ' && event.key !== 'Spacebar') return;
            const target = event.target;
            if (!(target instanceof Element)) return;
            if (target.matches('input, textarea, select, [contenteditable]')) return;
            const card = target.closest('.trazos-card-clickable[role="button"]');
            if (card === null || card.getAttribute('aria-disabled') === 'true') return;
            event.preventDefault();
        },
        true,
    );
}

/* Charts ------------------------------------------------------------------ */

const charts = new Map();
const chartKeys = ['ArrowUp', 'ArrowDown', 'ArrowLeft', 'ArrowRight', 'Home', 'End', ' '];

/**
 * Reports the width of a chart to .NET once per animation frame while it changes, so the chart
 * draws at its real size and its text never stretches. Safari 12 has no ResizeObserver: the chart
 * follows the window instead. Also keeps the arrow keys and Space from scrolling the page while
 * the plot has the focus, since the chart moves through its data with them.
 */
export function watchChart(root, dotnet) {
    let frame = 0;
    let last = 0;
    const measure = () => {
        frame = 0;
        const width = Math.round(root.getBoundingClientRect().width);
        if (width > 0 && width !== last) {
            last = width;
            dotnet.invokeMethodAsync('SetWidth', width);
        }
    };
    const schedule = () => {
        if (frame === 0) frame = requestAnimationFrame(measure);
    };
    const onKeyDown = (event) => {
        const target = event.target;
        if (!(target instanceof Element) || !target.classList.contains('trazos-chart-plot')) return;
        if (chartKeys.indexOf(event.key) >= 0) event.preventDefault();
    };

    measure();
    root.addEventListener('keydown', onKeyDown);
    let observer = null;
    if (typeof ResizeObserver !== 'undefined') {
        observer = new ResizeObserver(schedule);
        observer.observe(root);
    } else {
        window.addEventListener('resize', schedule);
    }

    charts.set(root, () => {
        if (observer !== null) observer.disconnect();
        else window.removeEventListener('resize', schedule);
        root.removeEventListener('keydown', onKeyDown);
        if (frame !== 0) cancelAnimationFrame(frame);
    });
}

export function unwatchChart(root) {
    const stop = charts.get(root);
    if (stop) stop();
    charts.delete(root);
}
