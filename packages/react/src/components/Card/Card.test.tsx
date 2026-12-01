import { render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { createRef } from 'react';
import { describe, expect, it, vi } from 'vitest';
import { Card } from './index';
import { expectNoA11yViolations } from '../../../test/a11y';
import cardCss from './Card.css?raw';

describe('Card', () => {
  it('renders a default card with only the body when no header or footer is given', () => {
    const { container } = render(<Card>Content</Card>);
    const card = container.firstElementChild;
    expect(card).toHaveClass('trazos-card-box', 'trazos-card-default');
    expect(card?.querySelector('.trazos-card-body')).toHaveTextContent('Content');
    expect(card?.querySelector('.trazos-card-header')).toBeNull();
    expect(card?.querySelector('.trazos-card-footer')).toBeNull();
  });

  it.each([
    ['default', 'trazos-card-default'],
    ['white', 'trazos-card-default'],
    ['lavender', 'trazos-card-lavender'],
    ['interactive', 'trazos-card-interactive'],
  ] as const)('maps variant %s to %s', (variant, className) => {
    const { container } = render(<Card variant={variant}>x</Card>);
    expect(container.firstElementChild).toHaveClass(className);
  });

  it('renders header, body and footer in order', () => {
    const { container } = render(
      <Card header={<span>Head</span>} footer={<span>Foot</span>}>
        Body
      </Card>,
    );
    const parts = [...(container.firstElementChild?.children ?? [])].map((el) => [el.className, el.textContent]);
    expect(parts).toEqual([
      ['trazos-card-header', 'Head'],
      ['trazos-card-body', 'Body'],
      ['trazos-card-footer', 'Foot'],
    ]);
  });

  it('calls onClick with the mouse event', async () => {
    const onClick = vi.fn();
    render(<Card onClick={onClick}>Click me</Card>);
    await userEvent.click(screen.getByText('Click me'));
    expect(onClick).toHaveBeenCalledTimes(1);
    expect(onClick.mock.calls[0]?.[0]).toHaveProperty('type', 'click');
  });

  it('forwards the ref, extra classes and native attributes', () => {
    const ref = createRef<HTMLDivElement>();
    render(
      <Card ref={ref} className="extra" data-x="1" title="Card title">
        x
      </Card>,
    );
    const card = screen.getByTitle('Card title');
    expect(ref.current).toBe(card);
    expect(card).toHaveClass('trazos-card-box', 'extra');
    expect(card).toHaveAttribute('data-x', '1');
  });

  it('has no accessibility violations', async () => {
    const { container } = render(
      <Card header={<h2>Title</h2>} footer={<p>Footer</p>}>
        <p>Body</p>
      </Card>,
    );
    await expectNoA11yViolations(container);
  });

  it.each(['olive', 'gold', 'wine', 'sky'] as const)('builds the %s tone from its tint, border and text tokens', (tone) => {
    render(<Card variant={tone}>Tone</Card>);
    expect(screen.getByText('Tone').parentElement).toHaveClass(`trazos-card-${tone}`);
    const rule = cardCss.match(new RegExp(`^\\.trazos-card-${tone} \\{[^}]*\\}`, 'm'))?.[0];
    expect(rule).toContain(`var(--trazos-${tone}-tint)`);
    expect(rule).toContain(`var(--trazos-${tone}-border)`);
    expect(rule).toContain(`var(--trazos-${tone}-text)`);
  });

  it('renders media above the body, outside the header divider', () => {
    const { container } = render(
      <Card media={<img src="/cover.png" alt="Cover" />} header="Title">
        Body
      </Card>,
    );
    const media = container.querySelector('.trazos-card-media');
    expect(media).toContainElement(screen.getByAltText('Cover'));
    expect(container.querySelector('.trazos-card-header')).not.toContainElement(screen.getByAltText('Cover'));
    expect(media?.nextElementSibling).toHaveClass('trazos-card-header');
  });

  it('renders no media wrapper without media', () => {
    const { container } = render(<Card>Body</Card>);
    expect(container.querySelector('.trazos-card-media')).toBeNull();
  });

  it('lets the body fill the card height with fill', () => {
    const { container, rerender } = render(<Card>Body</Card>);
    const box = container.firstElementChild as Element;
    expect(getComputedStyle(box).display).not.toBe('flex');
    rerender(<Card fill>Body</Card>);
    expect(getComputedStyle(box).display).toBe('flex');
    expect(getComputedStyle(box).flexDirection).toBe('column');
    const body = container.querySelector('.trazos-card-body') as Element;
    expect(getComputedStyle(body).display).toBe('flex');
    expect(getComputedStyle(body).flexGrow).toBe('1');
  });

  it('keeps plain cards non-focusable with no role or aria-pressed', () => {
    const { container } = render(<Card>Plain</Card>);
    const card = container.firstElementChild;
    expect(card).not.toBeNull();
    expect(card).not.toHaveAttribute('role');
    expect(card).not.toHaveAttribute('tabindex');
    expect(card).not.toHaveAttribute('aria-pressed');
    expect(card).not.toHaveAttribute('aria-disabled');
    expect(card).not.toHaveClass('trazos-card-clickable');
  });

  it('adds role="button" and tabIndex=0 when onClick is provided', () => {
    render(<Card onClick={() => {}}>Clickable</Card>);
    const card = screen.getByRole('button', { name: 'Clickable' });
    expect(card).toHaveAttribute('tabindex', '0');
    expect(card).toHaveClass('trazos-card-clickable');
  });

  it('activates onClick once on Enter (keydown) and Space (keyup) and prevents Space scroll', async () => {
    const user = userEvent.setup();
    const onClick = vi.fn();
    render(<Card onClick={onClick}>Action</Card>);
    const card = screen.getByRole('button', { name: 'Action' });
    card.focus();

    await user.keyboard('{Enter}');
    expect(onClick).toHaveBeenCalledTimes(1);

    const spaceDown = new KeyboardEvent('keydown', { key: ' ', bubbles: true, cancelable: true });
    card.dispatchEvent(spaceDown);
    expect(spaceDown.defaultPrevented).toBe(true);
    expect(onClick).toHaveBeenCalledTimes(1);

    await user.keyboard(' ');
    expect(onClick).toHaveBeenCalledTimes(2);
  });

  it('sets aria-pressed and selected class when selectable', () => {
    const { rerender } = render(
      <Card selectable selected={false}>
        Item
      </Card>,
    );
    const card = screen.getByRole('button', { name: 'Item' });
    expect(card).toHaveAttribute('aria-pressed', 'false');
    expect(card).toHaveAttribute('tabindex', '0');
    expect(card).not.toHaveClass('trazos-card-selected');

    rerender(
      <Card selectable selected>
        Item
      </Card>,
    );
    expect(card).toHaveAttribute('aria-pressed', 'true');
    expect(card).toHaveClass('trazos-card-selected');
  });

  it('renders badge slot in .trazos-card-badge', () => {
    const { container } = render(<Card badge={<span>3</span>}>Item</Card>);
    const badge = container.querySelector('.trazos-card-badge');
    expect(badge).toHaveTextContent('3');
  });

  it('sets aria-disabled, omits tabIndex, and ignores click and keyboard when disabled', async () => {
    const user = userEvent.setup();
    const onClick = vi.fn();
    render(
      <Card onClick={onClick} disabled>
        Disabled
      </Card>,
    );
    const card = screen.getByRole('button', { name: 'Disabled' });
    expect(card).toHaveAttribute('aria-disabled', 'true');
    expect(card).not.toHaveAttribute('tabindex');
    expect(card).toHaveClass('trazos-card-disabled');

    await user.click(card);
    card.dispatchEvent(new KeyboardEvent('keydown', { key: 'Enter', bubbles: true }));
    card.dispatchEvent(new KeyboardEvent('keyup', { key: ' ', bubbles: true }));
    expect(onClick).not.toHaveBeenCalled();
  });

  it('has no accessibility violations when selectable, badged, or disabled', async () => {
    const { container } = render(
      <div>
        <Card selectable selected badge={<span aria-label="2 selected">2</span>} onClick={() => {}}>
          <h3>Taco</h3>
        </Card>
        <Card selectable disabled onClick={() => {}}>
          <h3>Sold out</h3>
        </Card>
      </div>,
    );
    await expectNoA11yViolations(container);
  });
});
