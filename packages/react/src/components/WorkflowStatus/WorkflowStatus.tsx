import type { ComponentPropsWithRef } from 'react';
import { cx } from '../../internal/cx';
import { Button } from '../Button';
import { Stepper } from '../Progress';
import './WorkflowStatus.css';

/** One state of a workflow: a key the app and the actions use, and its text. */
export interface WorkflowState {
  /** Key of the state, such as `borrador`. */
  key: string;
  /** Text shown in the path, such as `Borrador`. */
  label: string;
}

/** One action of a workflow: the button that moves the work to another state. */
export interface WorkflowAction {
  /** Text of the button, such as `Approve`. */
  label: string;
  /** Key of the state the action leads to, such as `aprobado`. */
  target: string;
  /** Draws the button in the danger style, such as "Reject". */
  danger?: boolean;
  /** Shows the button but does not let the user choose it. */
  disabled?: boolean;
  /** Keys of the states the action is allowed from. When it is empty the action is allowed from every state. */
  allowedFrom?: readonly string[];
  /** Runs when the action is chosen. */
  onAction?: () => void;
}

export interface WorkflowStatusProps extends ComponentPropsWithRef<'div'> {
  /** The states of the path, in order. */
  states: readonly WorkflowState[];
  /** Key of the current state. */
  current: string;
  /** The actions of the workflow. Only the ones allowed from the current state show. */
  actions?: readonly WorkflowAction[];
  /** Accessible name of the path, such as the name of the workflow. */
  label?: string;
  /** Note shown when the workflow is over and no action is left. */
  completedText?: string;
  /** Called with the action that was chosen. */
  onAction?: (action: WorkflowAction) => void;
}

/**
 * The state of a workflow: the path of states with the current one marked, and
 * only the actions the user can take from there.
 */
export function WorkflowStatus({
  states,
  current,
  actions = [],
  label,
  completedText,
  onAction,
  className,
  ...rest
}: WorkflowStatusProps) {
  const steps = states.map((state) => ({ title: state.label }));
  const currentIndex = states.findIndex((state) => state.key === current);
  const allowed = actions.filter(
    (action) => action.allowedFrom == null || action.allowedFrom.length === 0 || action.allowedFrom.includes(current),
  );

  return (
    <div {...rest} className={cx('trazos-workflow', className)}>
      <Stepper steps={steps} current={currentIndex} label={label} className="trazos-workflow-steps" />

      {allowed.length > 0 && (
        <div className="trazos-workflow-actions">
          {allowed.map((action) => (
            <Button
              key={action.target}
              variant={action.danger ? 'wine' : 'primary'}
              disabled={action.disabled}
              onClick={() => {
                if (action.disabled) return;
                action.onAction?.();
                onAction?.(action);
              }}
            >
              {action.label}
            </Button>
          ))}
        </div>
      )}

      {allowed.length === 0 && completedText != null && completedText !== '' && (
        <p className="trazos-workflow-note">{completedText}</p>
      )}
    </div>
  );
}
