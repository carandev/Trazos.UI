import { render, screen, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { TrazosLocalizationProvider, localizationEs } from '../../localization';
import { Timeline, TimelineItem } from '.';
import { expectNoA11yViolations } from '../../../test/a11y';

function history(props: Partial<Parameters<typeof Timeline>[0]> = {}) {
  return (
    <Timeline label="Work history" locale="en-GB" {...props}>
      <TimelineItem start="2019-03-01" end="2021-12-31" title="Fixed-term contract" tone="gold" />
      <TimelineItem start="2022-02-09" ongoing title="Permanent contract" tone="olive">
        Analyst
      </TimelineItem>
      <TimelineItem start="2024-07-01" title="Salary change" />
      <TimelineItem start="2022-08-15" title="Position change" tone="sky" icon={<svg data-testid="icon" />} />
    </Timeline>
  );
}

function titles() {
  return screen.getAllByRole('listitem').map((item) => item.querySelector('.trazos-timeline-title')?.textContent);
}

describe('Timeline', () => {
  it('is an ordered list of the events, newest first', () => {
    render(history());
    expect(screen.getByRole('list', { name: 'Work history' }).tagName).toBe('OL');
    expect(titles()).toEqual(['Salary change', 'Position change', 'Permanent contract', 'Fixed-term contract']);
  });

  it('can put the oldest events first', () => {
    render(history({ order: 'oldestFirst' }));
    expect(titles()).toEqual(['Fixed-term contract', 'Permanent contract', 'Position change', 'Salary change']);
  });

  it('writes a date, a range and an open range with machine-readable times', () => {
    render(history());
    const items = screen.getAllByRole('listitem');
    expect(items[0]).toHaveTextContent('01/07/2024');
    expect(items[2]).toHaveTextContent('09/02/2022 – present');
    expect(items[3]).toHaveTextContent('01/03/2019 – 31/12/2021');
    expect(items[3]?.querySelectorAll('time')[1]).toHaveAttribute('datetime', '2021-12-31');
  });

  it('writes an open range in Spanish from the localization', () => {
    render(
      <TrazosLocalizationProvider localization={localizationEs} locale="es-CO">
        <Timeline>
          <TimelineItem start="2022-02-09" ongoing title="Contrato" />
        </Timeline>
      </TrazosLocalizationProvider>,
    );
    expect(screen.getByRole('listitem')).toHaveTextContent('Desde 09/02/2022 hasta hoy');
  });

  it('groups the events under a heading per year', () => {
    render(history({ groupByYear: true }));
    const headings = screen.getAllByRole('heading', { level: 3 }).map((heading) => heading.textContent);
    expect(headings).toEqual(['2024', '2022', '2019']);
    const group2022 = screen.getByRole('heading', { name: '2022' }).closest('li') as HTMLElement;
    expect(within(group2022).getAllByRole('listitem')).toHaveLength(2);
  });

  it('shows the tone, the icon, the detail and marks the ongoing event', () => {
    render(history());
    const permanent = screen.getByText('Permanent contract').closest('li');
    expect(permanent).toHaveClass('trazos-timeline-tone-olive', 'trazos-timeline-item-ongoing');
    expect(permanent).toHaveTextContent('Analyst');
    expect(screen.getByTestId('icon').closest('.trazos-timeline-marker')).toHaveAttribute('aria-hidden', 'true');
  });

  it('takes the heading level and the date format', () => {
    render(history({ groupByYear: true, headingLevel: 4, dateFormat: { month: 'short', year: 'numeric' } }));
    expect(screen.getAllByRole('heading', { level: 4 })).toHaveLength(3);
    expect(screen.getAllByRole('listitem').at(-1)).toHaveTextContent('Mar 2019 – Dec 2021');
  });

  it('has no accessibility violations', async () => {
    const { container } = render(history({ groupByYear: true }));
    await expectNoA11yViolations(container);
  });
});
