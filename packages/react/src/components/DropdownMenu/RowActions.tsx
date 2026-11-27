import { cx } from '../../internal/cx';
import { useTrazosLocalization } from '../../localization';
import { DropdownMenu } from './DropdownMenu';
import type { DropdownMenuAlign, DropdownMenuItem } from './DropdownMenu';
import './RowActions.css';

export interface RowActionsProps {
  /** The actions of the row. */
  items: readonly DropdownMenuItem[];
  /**
   * Accessible name of the trigger, such as "Actions of Juan". Without it the name
   * comes from the localization ("More actions").
   */
  label?: string;
  /** Where the menu opens relative to the trigger. */
  align?: DropdownMenuAlign;
  /** Called with the action that was chosen. */
  onSelect?: (item: DropdownMenuItem) => void;
  /** Extra CSS classes. */
  className?: string;
}

/**
 * The menu of the secondary actions of a row: a `DropdownMenu` with a `⋯` trigger,
 * so a table row shows one button instead of three to six of them.
 */
export function RowActions({ items, label, align = 'end', onSelect, className }: RowActionsProps) {
  const { localization } = useTrazosLocalization();

  return (
    <DropdownMenu
      items={items}
      label={label ?? localization.rowActionsLabel}
      align={align}
      onSelect={onSelect}
      className={cx('trazos-row-actions', className)}
      trigger={
        <svg
          className="trazos-row-actions-icon"
          xmlns="http://www.w3.org/2000/svg"
          viewBox="0 0 24 24"
          fill="currentColor"
          aria-hidden="true"
        >
          <circle cx="5" cy="12" r="1.7" />
          <circle cx="12" cy="12" r="1.7" />
          <circle cx="19" cy="12" r="1.7" />
        </svg>
      }
    />
  );
}
