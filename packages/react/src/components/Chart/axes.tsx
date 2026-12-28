import { cx } from '../../internal/cx';
import type { HorizontalLayout, VerticalLayout } from './layout';

/** The grid, the value labels on the left and the category labels at the bottom. */
export function VerticalAxes({ layout }: { layout: VerticalLayout }) {
  return (
    <>
      <g className="trazos-chart-grid">
        {layout.ticks.map((tick, i) => (
          <g key={`${String(i)}-${String(tick)}`}>
            <line
              className={cx('trazos-chart-grid-line', tick === 0 && 'trazos-chart-baseline')}
              x1={layout.x0}
              x2={layout.x1}
              y1={layout.y(tick)}
              y2={layout.y(tick)}
            />
            <text className="trazos-chart-axis-label" x={layout.x0 - 8} y={layout.y(tick)} dy="0.32em" textAnchor="end">
              {layout.tickLabels[i]}
            </text>
          </g>
        ))}
      </g>
      <g className="trazos-chart-categories">
        {layout.labels.map((label, i) =>
          i % layout.step === 0 ? (
            <g key={`${String(i)}-${label}`}>
              <text className="trazos-chart-axis-label" x={layout.center(i)} y={layout.y1 + 18} textAnchor="middle">
                {label}
              </text>
            </g>
          ) : null,
        )}
      </g>
    </>
  );
}

/** The grid, the value labels at the bottom and the category labels on the left. */
export function HorizontalAxes({ layout }: { layout: HorizontalLayout }) {
  return (
    <>
      <g className="trazos-chart-grid">
        {layout.ticks.map((tick, i) => (
          <g key={`${String(i)}-${String(tick)}`}>
            <line
              className={cx('trazos-chart-grid-line', tick === 0 && 'trazos-chart-baseline')}
              x1={layout.x(tick)}
              x2={layout.x(tick)}
              y1={layout.y0}
              y2={layout.y1}
            />
            <text className="trazos-chart-axis-label" x={layout.x(tick)} y={layout.y1 + 16} textAnchor="middle">
              {layout.tickLabels[i]}
            </text>
          </g>
        ))}
      </g>
      <g className="trazos-chart-categories">
        {layout.labels.map((label, i) => (
          <g key={`${String(i)}-${label}`}>
            <text className="trazos-chart-axis-label" x={layout.x0 - 8} y={layout.center(i)} dy="0.32em" textAnchor="end">
              {label}
            </text>
          </g>
        ))}
      </g>
    </>
  );
}
