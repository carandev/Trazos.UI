import { Children, isValidElement, type ComponentPropsWithRef, type ReactElement, type ReactNode } from 'react';
import { cx } from '../../internal/cx';
import { useTrazosLocalization } from '../../localization';
import './Timeline.css';

/** Mirrors `Trazos.UI.Components.TimelineTone`. */
export type TimelineTone = 'neutral' | 'olive' | 'gold' | 'wine' | 'sky' | 'lavender';
/** Mirrors `Trazos.UI.Components.TimelineOrder`. */
export type TimelineOrder = 'newestFirst' | 'oldestFirst';

export interface TimelineItemProps {
  /** The date of the event, or the start of its range, as `yyyy-MM-dd`. */
  start: string;
  /** The end of the range, as `yyyy-MM-dd`. */
  end?: string;
  /** The event has not ended: "Since 09/02/2022 to date". Wins over `end`. */
  ongoing?: boolean;
  title: string;
  /** Color of the marker. Defaults to `'neutral'`. */
  tone?: TimelineTone;
  /** Replaces the dot of the marker. */
  icon?: ReactNode;
  /** The detail of the event. */
  children?: ReactNode;
}

/**
 * Declares one event of a `<Timeline>`. It renders nothing by itself: the
 * timeline reads its props, sorts the events by date and draws them.
 */
export const TimelineItem: (props: TimelineItemProps) => null = () => null;

export interface TimelineProps extends Omit<ComponentPropsWithRef<'div'>, 'children'> {
  /** `TimelineItem` elements, in any order. */
  children?: ReactNode;
  /** Newest events first (the default) or oldest first. */
  order?: TimelineOrder;
  /** Groups the events under a heading per year of their start. */
  groupByYear?: boolean;
  /** Level of the year headings. Defaults to 3. */
  headingLevel?: 2 | 3 | 4 | 5 | 6;
  /** Accessible name of the list, such as "Work history". */
  label?: string;
  /** How a date is written. Defaults to the short date of the locale with two digits for the day and the month. */
  dateFormat?: Intl.DateTimeFormatOptions;
  /** BCP 47 locale of the dates. Defaults to the locale of the localization provider. */
  locale?: string;
  /** Dates of an event with a start and an end. {0} = start, {1} = end. */
  rangeFormat?: string;
  /** Dates of an event that has not ended. {0} = start. */
  ongoingFormat?: string;
}

interface DateParts {
  year: number;
  month: number;
  day: number;
}

function parseDate(value: string | undefined): DateParts | null {
  const match = value ? /^(\d{4})-(\d{2})-(\d{2})/.exec(value) : null;
  if (!match) return null;
  return { year: Number(match[1]), month: Number(match[2]), day: Number(match[3]) };
}

function sortKey(parts: DateParts | null): number {
  return parts ? parts.year * 10000 + parts.month * 100 + parts.day : Number.NEGATIVE_INFINITY;
}

/** Puts nodes in the slots {0}, {1} of a format. */
function fillNodes(format: string, nodes: readonly ReactNode[]): ReactNode[] {
  return format.split(/(\{\d+\})/).map((piece, index) => {
    const slot = /^\{(\d+)\}$/.exec(piece);
    const node = slot ? nodes[Number(slot[1])] : undefined;
    return <span key={String(index)}>{node ?? piece}</span>;
  });
}

interface ResolvedEvent {
  props: TimelineItemProps;
  start: DateParts | null;
  position: number;
}

/**
 * The history of a person or a record as dated events: contracts, changes of
 * position and salary, leaves. Each event has a date or a range, a title, a
 * tone and a detail. It is an ordered list, sorted by date and optionally
 * grouped by year. Not for the steps of a process: use Stepper or WorkflowStatus.
 */
export function Timeline({
  children,
  order = 'newestFirst',
  groupByYear = false,
  headingLevel = 3,
  label,
  dateFormat,
  locale: localeProp,
  rangeFormat,
  ongoingFormat,
  className,
  ...rest
}: TimelineProps) {
  const { localization, locale: providerLocale } = useTrazosLocalization();
  const locale = localeProp ?? providerLocale;
  const formatter = new Intl.DateTimeFormat(locale, {
    ...(dateFormat ?? { day: '2-digit', month: '2-digit', year: 'numeric' }),
    timeZone: 'UTC',
  });

  const events: ResolvedEvent[] = Children.toArray(children)
    .filter((child): child is ReactElement<TimelineItemProps> => isValidElement(child) && child.type === TimelineItem)
    .map((child, position) => ({ props: child.props, start: parseDate(child.props.start), position }));
  const direction = order === 'oldestFirst' ? 1 : -1;
  events.sort((a, b) => {
    const difference = sortKey(a.start) - sortKey(b.start);
    if (difference !== 0 && Number.isFinite(difference)) return difference * direction;
    if (a.start === null && b.start !== null) return 1;
    if (b.start === null && a.start !== null) return -1;
    return a.position - b.position;
  });

  const dateNode = (value: string) => {
    const parts = parseDate(value);
    const text = parts ? formatter.format(new Date(Date.UTC(parts.year, parts.month - 1, parts.day))) : value;
    return <time dateTime={parts ? value.slice(0, 10) : undefined}>{text}</time>;
  };

  const renderEvent = (event: ResolvedEvent) => {
    const { start, end, ongoing = false, title, tone = 'neutral', icon, children: detail } = event.props;
    let dates: ReactNode;
    if (ongoing) {
      dates = fillNodes(ongoingFormat ?? localization.timelineOngoingFormat, [dateNode(start)]);
    } else if (end) {
      dates = fillNodes(rangeFormat ?? localization.timelineRangeFormat, [dateNode(start), dateNode(end)]);
    } else {
      dates = dateNode(start);
    }
    return (
      <li
        key={`${String(event.position)}-${start}`}
        className={cx('trazos-timeline-item', `trazos-timeline-tone-${tone}`, ongoing && 'trazos-timeline-item-ongoing')}
      >
        <span className="trazos-timeline-marker" aria-hidden="true">
          {icon ?? <span className="trazos-timeline-dot" />}
        </span>
        <div className="trazos-timeline-content">
          <p className="trazos-timeline-date">{dates}</p>
          <p className="trazos-timeline-title">{title}</p>
          {detail != null && <div className="trazos-timeline-detail">{detail}</div>}
        </div>
      </li>
    );
  };

  const Heading = `h${String(headingLevel)}` as 'h3';
  let list: ReactNode;
  if (groupByYear) {
    const groups: { year: string; events: ResolvedEvent[] }[] = [];
    for (const event of events) {
      const year = event.start ? String(event.start.year) : '';
      const last = groups[groups.length - 1];
      if (last && last.year === year) last.events.push(event);
      else groups.push({ year, events: [event] });
    }
    list = (
      <ol className="trazos-timeline-groups" aria-label={label}>
        {groups.map((group, index) => (
          <li key={`${String(index)}-${group.year}`} className="trazos-timeline-group">
            <Heading className="trazos-timeline-year">{group.year}</Heading>
            <ol className="trazos-timeline-list">{group.events.map(renderEvent)}</ol>
          </li>
        ))}
      </ol>
    );
  } else {
    list = (
      <ol className="trazos-timeline-list" aria-label={label}>
        {events.map(renderEvent)}
      </ol>
    );
  }

  return (
    <div {...rest} className={cx('trazos-timeline', className)}>
      {list}
    </div>
  );
}
