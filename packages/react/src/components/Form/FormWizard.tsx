import { Children, isValidElement, useEffect, useRef, useState, type ComponentPropsWithRef, type ReactElement } from 'react';
import { cx } from '../../internal/cx';
import { useTrazosLocalization } from '../../localization';
import { Button } from '../Button';
import { FormActions } from '../FormLayout';
import { Stepper } from '../Progress';
import './FormWizard.css';

export interface FormWizardStepProps extends ComponentPropsWithRef<'div'> {
  title: string;
  /** Short text under the title in the list of steps. */
  description?: string;
  /**
   * Checks the step before moving on. Show your own errors here, with the `error` of each field;
   * `false` keeps the user on the step and moves the focus to the first invalid field.
   */
  validate?: () => boolean | Promise<boolean>;
}

/** One step of a `FormWizard`, which must be its direct parent. */
export function FormWizardStep({
  title,
  // The wizard reads these two from the element; they must not reach the <div>.
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  description,
  // eslint-disable-next-line @typescript-eslint/no-unused-vars
  validate,
  className,
  children,
  ...rest
}: FormWizardStepProps) {
  return (
    <div
      data-trazos-flow=""
      {...rest}
      role="group"
      aria-label={title}
      tabIndex={-1}
      className={cx('trazos-form-wizard-step', className)}
    >
      {children}
    </div>
  );
}

export interface FormWizardProps extends Omit<ComponentPropsWithRef<'div'>, 'onSubmit'> {
  /** Zero-based index of the current step (controlled). */
  current?: number;
  /** Initial step for uncontrolled use. */
  defaultCurrent?: number;
  onCurrentChange?: (current: number) => void;
  /** Called on the last step when every step is valid. The button stays busy while its promise is pending. */
  onFinish?: () => unknown;
  /** Accessible name of the list of steps, such as the name of the process. */
  label?: string;
  backText?: string;
  nextText?: string;
  /** Text of the button of the last step. */
  finishText?: string;
}

/**
 * A long form split into `FormWizardStep` steps, with a `Stepper` on top. It renders the `<form>`.
 *
 * The next button (or Enter) runs the `validate` of the current step and moves on when it passes. The
 * last step runs them all again, and goes back to the first one that fails. Every step stays in the
 * page, so what the user typed is kept when they move between steps.
 */
export function FormWizard({
  current: controlled,
  defaultCurrent = 0,
  onCurrentChange,
  onFinish,
  label,
  backText,
  nextText,
  finishText,
  className,
  children,
  ...rest
}: FormWizardProps) {
  const { localization } = useTrazosLocalization();
  const [inner, setInner] = useState(defaultCurrent);
  const [isBusy, setIsBusy] = useState(false);
  // `count` makes each request run once, after the render that shows the step or its errors.
  const [focus, setFocus] = useState<{ target: 'step' | 'invalid'; count: number }>({ target: 'step', count: 0 });
  const formRef = useRef<HTMLFormElement>(null);

  const steps = Children.toArray(children).filter((child): child is ReactElement<FormWizardStepProps> =>
    isValidElement(child),
  );
  const current = controlled ?? inner;
  const isLast = current >= steps.length - 1;

  useEffect(() => {
    if (focus.count === 0) return;
    const panel = formRef.current?.querySelector<HTMLElement>('.trazos-form-wizard-step:not([hidden])');
    if (focus.target === 'step') panel?.focus();
    else panel?.querySelector<HTMLElement>('[aria-invalid="true"]')?.focus();
  }, [focus]);

  const goTo = (index: number, target: 'step' | 'invalid') => {
    if (index !== current) {
      if (controlled === undefined) setInner(index);
      onCurrentChange?.(index);
    }
    setFocus((f) => ({ target, count: f.count + 1 }));
  };

  const submit = async () => {
    if (isBusy) return;
    setIsBusy(true);
    try {
      for (let i = isLast ? 0 : current; i <= current; i++) {
        if ((await steps[i]?.props.validate?.()) === false) {
          goTo(i, 'invalid');
          return;
        }
      }
      if (isLast) await onFinish?.();
      else goTo(current + 1, 'step');
    } catch (reason) {
      console.error(reason);
    } finally {
      setIsBusy(false);
    }
  };

  return (
    <div {...rest} className={cx('trazos-form-wizard', className)}>
      <Stepper
        steps={steps.map(({ props }) => ({ title: props.title, description: props.description }))}
        current={current}
        label={label}
      />
      <form
        ref={formRef}
        className="trazos-form-wizard-form"
        noValidate
        onSubmit={(event) => {
          event.preventDefault();
          void submit();
        }}
      >
        {steps.map((step, index) => (
          <FormWizardStep {...step.props} key={step.key ?? index} hidden={index !== current} />
        ))}
        <FormActions align="between" className="trazos-form-wizard-actions">
          {current > 0 ? (
            <Button
              variant="outline"
              disabled={isBusy}
              onClick={() => {
                goTo(current - 1, 'step');
              }}
            >
              {backText ?? localization.wizardBackText}
            </Button>
          ) : (
            <span />
          )}
          <Button type="submit" loading={isBusy}>
            {isLast ? (finishText ?? localization.wizardFinishText) : (nextText ?? localization.wizardNextText)}
          </Button>
        </FormActions>
      </form>
    </div>
  );
}
