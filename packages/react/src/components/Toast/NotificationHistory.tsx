import type { ComponentPropsWithRef } from 'react';
import { cx } from '../../internal/cx';
import { useTrazosLocalization } from '../../localization';
import { VisuallyHidden } from '../VisuallyHidden';
import { toastIconPaths, useNotificationHistory, type ToastNotification } from './Toast';
import './NotificationHistory.css';

export interface NotificationHistoryProps extends Omit<ComponentPropsWithRef<'section'>, 'title' | 'children'> {
  /** Heading of the panel. */
  title?: string;
  /** Text shown when there are no notifications. */
  emptyText?: string;
  /** Most notifications to show. Defaults to every one the provider keeps. */
  maxItems?: number;
  /** Text of the time of a notification. Defaults to the short time of the locale. */
  timeFormat?: (notification: ToastNotification) => string;
}

/** Panel with the recent notifications of the nearest `ToastProvider`, newest first. */
export function NotificationHistory({ title, emptyText, maxItems, timeFormat, className, ...rest }: NotificationHistoryProps) {
  const { localization, locale } = useTrazosLocalization();
  const { history, clearHistory } = useNotificationHistory();
  const items = history.slice(0, maxItems);
  const heading = title ?? localization.notificationHistoryTitle;
  const typeNames = {
    success: localization.toastSuccessLabel,
    error: localization.toastErrorLabel,
    warning: localization.toastWarningLabel,
    info: localization.toastInfoLabel,
  };
  const timeText =
    timeFormat ?? ((item: ToastNotification) => item.createdAt.toLocaleTimeString(locale, { hour: 'numeric', minute: '2-digit' }));

  return (
    <section aria-label={heading} {...rest} className={cx('trazos-notifications', className)}>
      <div className="trazos-notifications-header">
        <h2 className="trazos-notifications-title">{heading}</h2>
        {items.length > 0 && (
          <button type="button" className="trazos-notifications-clear" onClick={clearHistory}>
            {localization.notificationHistoryClearText}
          </button>
        )}
      </div>
      {items.length === 0 ? (
        <p className="trazos-notifications-empty">{emptyText ?? localization.notificationHistoryEmptyText}</p>
      ) : (
        <ul className="trazos-notifications-list">
          {items.map((item) => (
            <li key={item.id} className={cx('trazos-notifications-item', `trazos-notifications-${item.type}`)}>
              <span className="trazos-notifications-icon" aria-hidden="true">
                <svg xmlns="http://www.w3.org/2000/svg" fill="none" viewBox="0 0 24 24" strokeWidth="2.5" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" d={toastIconPaths[item.type]} />
                </svg>
              </span>
              <div className="trazos-notifications-content">
                <VisuallyHidden>{typeNames[item.type]}</VisuallyHidden>
                {item.title && <strong className="trazos-notifications-item-title">{item.title}</strong>}
                <p className="trazos-notifications-message">{item.message}</p>
              </div>
              <time className="trazos-notifications-time" dateTime={item.createdAt.toISOString()}>
                {timeText(item)}
              </time>
            </li>
          ))}
        </ul>
      )}
    </section>
  );
}
