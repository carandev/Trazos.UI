import { Money, NumberDisplay } from '@carandev/trazos-ui';

export default function Demo() {
  return (
    <div className="docs-stack">
      <div className="docs-row">
        <Money value={1750905} currency="COP" locale="es-CO" />
        <Money value={1750905} currency="USD" locale="es-CO" />
        <Money value={-1750905} currency="COP" locale="es-CO" />
      </div>
      <div className="docs-row">
        <NumberDisplay value={56.5} locale="es-CO" />
        <NumberDisplay value={4} locale="es-CO" decimals={4} />
        <NumberDisplay value={4} locale="es-CO" maximumDecimals={2} />
      </div>
    </div>
  );
}
