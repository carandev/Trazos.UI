import type { ComponentPropsWithRef, MouseEvent, ReactNode } from 'react';
import { cx } from '../../internal/cx';
import { TrazosLink } from '../Link/TrazosLinkProvider';
import './ActionList.css';

/** List of rows with free content, each one a link, a button or plain content. */
export function ActionList({ className, ...rest }: ComponentPropsWithRef<'ul'>) {
  return <ul data-trazos-block="" {...rest} className={cx('trazos-action-list', className)} />;
}

export interface ActionListItemProps extends Omit<ComponentPropsWithRef<'li'>, 'onClick'> {
  /** Makes the row a link. */
  href?: string;
  /** Makes the row a button, or runs along with the link when `href` is set. */
  onClick?: (event: MouseEvent<HTMLElement>) => void;
  /** Marks the row as the current one. */
  selected?: boolean;
  disabled?: boolean;
  /** Buttons or menus of the row. They stay outside its clickable area. */
  trailing?: ReactNode;
}

/** One row of an `ActionList`. `className` and native attributes go to the `<li>`. */
export function ActionListItem({
  href,
  onClick,
  selected = false,
  disabled = false,
  trailing,
  className,
  children,
  ...rest
}: ActionListItemProps) {
  const current = selected || undefined;
  const actionClass = 'trazos-action-list-content trazos-action-list-action';
  return (
    <li
      {...rest}
      className={cx(
        'trazos-action-list-item',
        selected && 'trazos-action-list-item-selected',
        disabled && 'trazos-action-list-item-disabled',
        className,
      )}
    >
      {href && !disabled ? (
        <TrazosLink href={href} className={actionClass} aria-current={current} onClick={onClick}>
          {children}
        </TrazosLink>
      ) : onClick || href ? (
        <button type="button" className={actionClass} aria-current={current} disabled={disabled} onClick={onClick}>
          {children}
        </button>
      ) : (
        <div className="trazos-action-list-content" aria-current={current}>
          {children}
        </div>
      )}
      {trailing != null && <div className="trazos-action-list-trailing">{trailing}</div>}
    </li>
  );
}
