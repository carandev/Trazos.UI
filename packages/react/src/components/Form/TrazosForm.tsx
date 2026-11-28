import { useCallback, useEffect, useRef, useState, type ComponentPropsWithRef, type SubmitEvent } from 'react';
import { cx } from '../../internal/cx';
import { useTrazosLocalization } from '../../localization';
import './TrazosForm.css';

export interface TrazosFormProps extends Omit<ComponentPropsWithRef<'form'>, 'onSubmit'> {
  onSubmit?: (event: SubmitEvent<HTMLFormElement>) => void;
  /** Validation error messages to show above the fields. Omit or pass an empty array to hide the summary. */
  errors?: readonly string[];
  /** Accessible heading for the error summary when `errors` is non-empty. */
  errorSummaryLabel?: string;
  /**
   * Replaces the summary heading with the number of fields that need attention ("Faltan 7 campos").
   * Off by default.
   */
  showMissingFieldsCount?: boolean;
  /** Number of invalid fields for the headline when a field has several messages. Defaults to `errors.length`. */
  invalidFieldCount?: number;
  /**
   * After a submit, moves the focus to the first field marked `aria-invalid="true"`, in page order,
   * once the app has rendered its errors. Off by default.
   */
  focusFirstInvalidField?: boolean;
}

/**
 * Structural form wrapper: prevents the native page reload on submit (so
 * callers do not repeat `event.preventDefault()` in every handler, mirroring
 * what Blazor's `EditForm` does for Trazos callers) and renders an optional
 * validation-summary slot above the fields.
 *
 * Unlike the Blazor `TrazosForm`, this is **not** a `DataAnnotationsValidator`
 * port: React has no model-annotation validation framework, so this component
 * wires no validation of its own. Compute your own messages (react-hook-form,
 * Zod, hand-rolled) and pass them through `errors`.
 */
export function TrazosForm({
  onSubmit,
  errors,
  errorSummaryLabel,
  showMissingFieldsCount = false,
  invalidFieldCount,
  focusFirstInvalidField = false,
  className,
  ref,
  children,
  ...rest
}: TrazosFormProps) {
  const { localization } = useTrazosLocalization();
  const hasErrors = errors != null && errors.length > 0;
  const formRef = useRef<HTMLFormElement | null>(null);
  // One stable callback for the lifetime of `ref`, so the app's ref runs on mount and unmount only,
  // and a cleanup it returns (React 19) is passed through.
  const setRef = useCallback(
    (node: HTMLFormElement | null) => {
      formRef.current = node;
      if (typeof ref === 'function') {
        const cleanup = ref(node);
        if (typeof cleanup === 'function') {
          return () => {
            formRef.current = null;
            cleanup();
          };
        }
        return;
      }
      if (ref != null) ref.current = node;
    },
    [ref],
  );
  // Counts submits so the effect below runs after the render that shows the app's errors.
  const [submitCount, setSubmitCount] = useState(0);
  const handledSubmit = useRef(0);

  useEffect(() => {
    if (!focusFirstInvalidField || submitCount === handledSubmit.current) return;
    const invalid = formRef.current?.querySelector<HTMLElement>('[aria-invalid="true"]');
    if (invalid == null) return;
    handledSubmit.current = submitCount;
    invalid.focus();
  });

  const count = invalidFieldCount ?? errors?.length ?? 0;
  const title = showMissingFieldsCount
    ? count === 1
      ? localization.formMissingFieldsOne
      : localization.formMissingFieldsFormat.replace('{0}', String(count))
    : (errorSummaryLabel ?? localization.formErrorSummaryLabel);

  return (
    <form
      {...rest}
      ref={setRef}
      className={cx('trazos-form', className)}
      onSubmit={(event) => {
        event.preventDefault();
        onSubmit?.(event);
        if (focusFirstInvalidField) setSubmitCount((n) => n + 1);
      }}
    >
      {hasErrors && (
        <div className="trazos-form-summary" role="alert">
          <p className="trazos-form-summary-title">{title}</p>
          <ul>
            {errors.map((message, index) => (
              <li key={index}>{message}</li>
            ))}
          </ul>
        </div>
      )}
      {children}
    </form>
  );
}
