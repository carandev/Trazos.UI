import { useState, type ComponentPropsWithRef } from 'react';
import { cx } from '../../internal/cx';
import { useFieldIds } from '../../internal/field/FieldShell';
import { useTrazosLocalization } from '../../localization';
import './QuantityStepper.css';

export interface QuantityStepperProps
  extends Omit<ComponentPropsWithRef<'div'>, 'defaultValue' | 'onChange'> {
  label?: string;
  /** Keeps the label as written instead of uppercase, for labels that hold data (a name, an amount). */
  keepCase?: boolean;
  /** Controlled integer value. */
  value?: number;
  /** Initial integer value for uncontrolled use. Defaults to `0`. */
  defaultValue?: number;
  /** Called with the new integer value when the user steps up or down. */
  onValueChange?: (value: number) => void;
  /** Smallest allowed value. Values are clamped and the decrease button disables at this bound. */
  min?: number;
  /** Largest allowed value. Values are clamped and the increase button disables at this bound. */
  max?: number;
  /** Amount added or subtracted per click. Defaults to `1`. */
  step?: number;
  disabled?: boolean;
  required?: boolean;
  helperText?: string;
  /** Error message; when set it replaces the helper text and flags the control. */
  error?: string;
  /** Accessible name of the decrease button. Defaults to `localization.quantityDecreaseLabel`. */
  decreaseLabel?: string;
  /** Accessible name of the increase button. Defaults to `localization.quantityIncreaseLabel`. */
  increaseLabel?: string;
}

function clamp(candidate: number, min?: number, max?: number): number {
  let next = Math.trunc(candidate);
  if (min !== undefined && next < min) next = min;
  if (max !== undefined && next > max) next = max;
  return next;
}

/**
 * Compact integer quantity stepper (− / value / +) with optional bounds, step size,
 * and 44px touch hit areas. Uses `role="group"` with `aria-live="polite"` on the
 * value so screen readers announce changes when pressing the buttons.
 */
export function QuantityStepper({
  id,
  label,
  keepCase = false,
  value,
  defaultValue = 0,
  onValueChange,
  min,
  max,
  step = 1,
  disabled = false,
  required = false,
  helperText,
  error,
  decreaseLabel,
  increaseLabel,
  className,
  'aria-label': ariaLabel,
  'aria-describedby': ariaDescribedBy,
  ...rest
}: QuantityStepperProps) {
  const { localization } = useTrazosLocalization();
  const [inner, setInner] = useState<number>(() => clamp(defaultValue, min, max));
  const current = value !== undefined ? value : inner;
  const ids = useFieldIds('trazos-qty', id, helperText, error, ariaDescribedBy);
  const labelId = `${ids.inputId}-label`;

  const effectiveDecreaseLabel = decreaseLabel ?? localization.quantityDecreaseLabel;
  const effectiveIncreaseLabel = increaseLabel ?? localization.quantityIncreaseLabel;
  const isDecreaseDisabled = disabled || (min !== undefined && current <= min);
  const isIncreaseDisabled = disabled || (max !== undefined && current >= max);
  const effectiveStep = Math.max(1, Math.trunc(step));

  const update = (next: number) => {
    const clamped = clamp(next, min, max);
    if (value === undefined) setInner(clamped);
    onValueChange?.(clamped);
  };

  const decrement = () => {
    if (isDecreaseDisabled) return;
    update(current - effectiveStep);
  };

  const increment = () => {
    if (isIncreaseDisabled) return;
    update(current + effectiveStep);
  };

  return (
    <div className={cx('trazos-input-group', 'trazos-qty-group', className)}>
      {label && (
        <label
          id={labelId}
          className={cx('trazos-input-label', keepCase && 'trazos-input-label-keep-case')}
        >
          {label}
          {required && (
            <span className="trazos-input-required" aria-hidden="true">
              *
            </span>
          )}
        </label>
      )}

      <div
        {...rest}
        id={ids.inputId}
        role="group"
        className={cx(
          'trazos-qty',
          ids.hasError && 'trazos-qty-has-error',
          disabled && 'trazos-qty-disabled',
        )}
        aria-labelledby={label ? labelId : undefined}
        aria-label={label ? undefined : ariaLabel}
        aria-describedby={ids.describedBy}
      >
        <button
          type="button"
          className="trazos-qty-btn trazos-qty-dec"
          aria-label={effectiveDecreaseLabel}
          disabled={isDecreaseDisabled}
          onClick={decrement}
        >
          −
        </button>
        <span className="trazos-qty-value" aria-live="polite" aria-atomic="true">
          {current}
        </span>
        <button
          type="button"
          className="trazos-qty-btn trazos-qty-inc"
          aria-label={effectiveIncreaseLabel}
          disabled={isIncreaseDisabled}
          onClick={increment}
        >
          +
        </button>
      </div>

      {ids.showHelper && (
        <p id={ids.helperId} className="trazos-input-helper">
          {helperText}
        </p>
      )}

      {ids.hasError && (
        <p id={ids.errorId} className="trazos-input-error" role="alert">
          {error}
        </p>
      )}
    </div>
  );
}
