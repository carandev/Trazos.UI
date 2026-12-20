import type { ComponentPropsWithRef, KeyboardEvent, MouseEvent, ReactNode } from 'react';
import { cx } from '../../internal/cx';
import './Card.css';

/**
 * Mirrors `Trazos.UI.Components.CardVariant`. `white` renders like `default`, as in Razor.
 */
export type CardVariant = 'default' | 'white' | 'lavender' | 'interactive' | 'olive' | 'gold' | 'wine' | 'sky';

export interface CardProps extends ComponentPropsWithRef<'div'> {
  variant?: CardVariant;
  /** Rendered above the header and body, such as a cover image. It keeps its own aspect ratio. */
  media?: ReactNode;
  header?: ReactNode;
  footer?: ReactNode;
  /** Makes the body fill the card height, so `margin-top: auto` pins a row to the bottom in an equal-height grid. */
  fill?: boolean;
  /** Enables toggle selection semantics (`aria-pressed`) and keyboard operability. */
  selectable?: boolean;
  /** Whether the card is currently selected (`aria-pressed="true"`). */
  selected?: boolean;
  /** Disables click and keyboard activation (`aria-disabled="true"`, not focusable). */
  disabled?: boolean;
  /** Optional badge content (for example a count) positioned in the top-right corner. */
  badge?: ReactNode;
}

const variantClass: Record<CardVariant, string> = {
  default: 'default',
  white: 'default',
  lavender: 'lavender',
  interactive: 'interactive',
  olive: 'olive',
  gold: 'gold',
  wine: 'wine',
  sky: 'sky',
};

/**
 * Sketch-bordered surface. When `onClick` or `selectable` is set, it renders with `role="button"`
 * and keyboard activation (Enter/Space); do not nest interactive elements such as buttons or links inside.
 */
export function Card({
  variant = 'default',
  media,
  header,
  footer,
  fill = false,
  selectable = false,
  selected = false,
  disabled = false,
  badge,
  className,
  children,
  onClick,
  onKeyDown,
  onKeyUp,
  role,
  tabIndex,
  ...rest
}: CardProps) {
  const isSelectable = selectable || selected;
  const hasAction = Boolean(onClick) || isSelectable;
  const isInteractive = hasAction && !disabled;

  const handleClick = (event: MouseEvent<HTMLDivElement>) => {
    if (disabled) {
      event.preventDefault();
      return;
    }
    onClick?.(event);
  };

  const handleKeyDown = (event: KeyboardEvent<HTMLDivElement>) => {
    onKeyDown?.(event);
    if (!isInteractive || event.defaultPrevented) return;
    if (event.key === 'Enter') {
      event.preventDefault();
      event.currentTarget.click();
    } else if (event.key === ' ' || event.key === 'Spacebar') {
      event.preventDefault();
    }
  };

  const handleKeyUp = (event: KeyboardEvent<HTMLDivElement>) => {
    onKeyUp?.(event);
    if (!isInteractive || event.defaultPrevented) return;
    if (event.key === ' ' || event.key === 'Spacebar') {
      event.preventDefault();
      event.currentTarget.click();
    }
  };

  return (
    <div
      {...rest}
      role={role ?? (hasAction ? 'button' : undefined)}
      tabIndex={tabIndex ?? (isInteractive ? 0 : undefined)}
      aria-pressed={isSelectable ? selected : undefined}
      aria-disabled={disabled ? true : undefined}
      onClick={hasAction || disabled ? handleClick : undefined}
      onKeyDown={isInteractive || onKeyDown ? handleKeyDown : undefined}
      onKeyUp={isInteractive || onKeyUp ? handleKeyUp : undefined}
      className={cx(
        'trazos-card-box',
        `trazos-card-${variantClass[variant]}`,
        fill && 'trazos-card-fill',
        isInteractive && 'trazos-card-clickable',
        selected && 'trazos-card-selected',
        disabled && 'trazos-card-disabled',
        className,
      )}
    >
      {badge != null && <div className="trazos-card-badge">{badge}</div>}
      {media != null && <div className="trazos-card-media">{media}</div>}
      {header != null && <div className="trazos-card-header">{header}</div>}
      <div className="trazos-card-body" data-trazos-flow={fill ? undefined : ''}>{children}</div>
      {footer != null && <div className="trazos-card-footer">{footer}</div>}
    </div>
  );
}
