import { useState } from 'react';
import { Badge, Card } from '@carandev/trazos-ui';
import { t } from '../../i18n';

const ITEMS = [
  { id: 'taco', name: 'Taco al pastor', price: '$12.000' },
  { id: 'arepa', name: 'Arepa rellena', price: '$10.000' },
  { id: 'limonada', name: 'Limonada', price: '$6.000' },
] as const;

export default function Demo() {
  const [counts, setCounts] = useState<Record<string, number>>({ taco: 2 });

  const toggle = (id: string) => {
    setCounts((prev) => ({ ...prev, [id]: (prev[id] ?? 0) + 1 }));
  };

  return (
    <div className="docs-grid-2">
      {ITEMS.map((item) => {
        const count = counts[item.id] ?? 0;
        return (
          <Card
            key={item.id}
            selectable
            selected={count > 0}
            badge={
              count > 0 ? (
                <Badge variant="success" aria-label={t(`${count} selected`, `${count} seleccionados`)}>
                  {count}
                </Badge>
              ) : undefined
            }
            onClick={() => toggle(item.id)}
          >
            <h3 className="trazos-heading">{item.name}</h3>
            <p className="docs-muted">{item.price}</p>
          </Card>
        );
      })}
      <Card selectable disabled>
        <h3 className="trazos-heading">{t('Sold out', 'Agotado')}</h3>
        <p className="docs-muted">{t('Unavailable', 'No disponible')}</p>
      </Card>
    </div>
  );
}
