import { Children, isValidElement, useMemo } from 'react';
import type { ComponentPropsWithRef, FC, ReactNode } from 'react';
import { cx } from '../../internal/cx';
import { useTrazosLocalization } from '../../localization';
import { DropdownMenu } from '../DropdownMenu';
import type { DropdownMenuAlign, DropdownMenuItem } from '../DropdownMenu';
import './UserMenu.css';

export interface UserMenuItemProps {
  /** Optional identifier reported in `onSelect`. */
  id?: string;
  /** Text shown in the item when `children` is not a string or is omitted. */
  text?: string;
  /** When set, the item renders as a link to this address. */
  href?: string;
  /** Draws the item in the danger style, such as "Sign out". */
  danger?: boolean;
  /** Shows the item but does not let the user choose it. */
  disabled?: boolean;
  /** Explains why the item is disabled, shown as a tooltip and hint. */
  disabledReason?: string;
  /** Shows a loading spinner on the item and prevents clicking it. */
  loading?: boolean;
  /** Makes the item a separator line instead of an action. */
  isSeparator?: boolean;
  /** Runs when the item is chosen. */
  onSelect?: () => void | Promise<void>;
  /** Content of the item. */
  children?: ReactNode;
}

/**
 * One entry inside a `UserMenu`, such as a profile link, a separator, or a
 * danger action like signing out.
 */
export const UserMenuItem: FC<UserMenuItemProps> = () => null;

export interface UserMenuProps extends Omit<ComponentPropsWithRef<'div'>, 'onSelect'> {
  /** Display name of the signed-in user. */
  name?: string;
  /** Email address of the signed-in user. Shown when `name` is not set. */
  email?: string;
  /** Optional URL of the user's avatar image. */
  avatarUrl?: string;
  /**
   * Initials shown when `avatarUrl` is not set. Computed from `name` or `email`
   * by default; pass an empty string to hide initials.
   */
  initials?: string;
  /** Accessible name of the trigger button. Defaults to `localization.userMenuLabel`. */
  label?: string;
  /** Where the menu opens relative to the trigger. */
  align?: DropdownMenuAlign;
  /** Disables the trigger, so the menu cannot be opened. */
  disabled?: boolean;
  /** Menu entries as data, in addition to or instead of `UserMenuItem` children. */
  items?: readonly DropdownMenuItem[];
  /** Called when a menu entry is chosen. */
  onSelect?: (item: DropdownMenuItem) => void | Promise<void>;
  /** Declarative `UserMenuItem` entries. */
  children?: ReactNode;
}

function computeInitials(name?: string, email?: string): string | null {
  const trimmedName = name?.trim();
  if (trimmedName) {
    const parts = trimmedName.split(/\s+/);
    const first = parts[0]?.[0];
    const last = parts[parts.length - 1]?.[0];
    if (parts.length >= 2 && first && last) {
      return `${first.toLocaleUpperCase()}${last.toLocaleUpperCase()}`;
    }
    if (first) {
      return first.toLocaleUpperCase();
    }
  }

  const trimmedEmail = email?.trim();
  const firstEmailChar = trimmedEmail?.[0];
  if (firstEmailChar) {
    return firstEmailChar.toLocaleUpperCase();
  }

  return null;
}

/**
 * A user account menu for the `userMenu` slot of `AppShell`.
 *
 * Shows the user's name or email with an optional avatar or initials, and opens
 * a `DropdownMenu` with account actions passed as `UserMenuItem` children or
 * `items`.
 */
export function UserMenu({
  name,
  email,
  avatarUrl,
  initials,
  label,
  align = 'end',
  disabled = false,
  items,
  onSelect,
  children,
  className,
  ...rest
}: UserMenuProps) {
  const { localization } = useTrazosLocalization();
  const labelText = label ?? localization.userMenuLabel;

  const displayName = name?.trim() || email?.trim() || null;

  const resolvedInitials =
    initials !== undefined
      ? initials.trim() || null
      : computeInitials(name, email);

  const allItems = useMemo<DropdownMenuItem[]>(() => {
    const childItems: DropdownMenuItem[] = [];
    Children.forEach(children, (child) => {
      if (!isValidElement<UserMenuItemProps>(child) || child.type !== UserMenuItem) {
        return;
      }
      const props = child.props;
      childItems.push({
        id: props.id,
        text: props.text ?? (typeof props.children === 'string' ? props.children : ''),
        href: props.href,
        danger: props.danger,
        disabled: props.disabled,
        disabledReason: props.disabledReason,
        loading: props.loading,
        isSeparator: props.isSeparator,
        onSelect: props.onSelect,
        children: props.children,
      });
    });
    return [...(items ?? []), ...childItems];
  }, [items, children]);

  return (
    <div {...rest} className={cx('trazos-user-menu', className)}>
      <DropdownMenu
        items={allItems}
        label={labelText}
        align={align}
        disabled={disabled}
        onSelect={onSelect}
        trigger={
          <>
            {avatarUrl?.trim() ? (
              <img className="trazos-user-menu-avatar" src={avatarUrl} alt="" aria-hidden="true" />
            ) : resolvedInitials !== null ? (
              <span className="trazos-user-menu-initials" aria-hidden="true">
                {resolvedInitials}
              </span>
            ) : null}
            {displayName !== null && <span className="trazos-user-menu-name">{displayName}</span>}
            <span className="trazos-user-menu-arrow" aria-hidden="true">
              <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth="2" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" d="m19.5 8.25-7.5 7.5-7.5-7.5" />
              </svg>
            </span>
          </>
        }
      />
    </div>
  );
}
