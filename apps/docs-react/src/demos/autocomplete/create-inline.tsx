import { useState } from 'react';
import { AutocompleteSelect } from '@carandev/trazos-ui';
import { t } from '../../i18n';

interface Position {
  id: number;
  name: string;
}

const initialPositions: Position[] = [
  { id: 1, name: 'Analyst' },
  { id: 2, name: 'Designer' },
  { id: 3, name: 'Developer' },
];

export default function Demo() {
  const [positions, setPositions] = useState<Position[]>(initialPositions);
  const [positionId, setPositionId] = useState<number | null>(null);

  const handleCreate = (name: string) => {
    const next = { id: positions.length + 1, name };
    setPositions((prev) => [...prev, next]);
    setPositionId(next.id);
  };

  return (
    <div className="docs-stack">
      <AutocompleteSelect<Position, number>
        label={t('Position', 'Cargo')}
        placeholder={t('Type to search or create…', 'Escribe para buscar o crear…')}
        items={positions}
        itemText={(p) => p.name}
        valueSelector={(p) => p.id}
        value={positionId}
        onValueChange={setPositionId}
        onCreate={handleCreate}
        createTextFormat={t('Create «{0}»', 'Crear «{0}»')}
        noResultsText={t('No results', 'Sin resultados')}
        clearText={t('Clear selection', 'Quitar selección')}
      />
      <p className="docs-demo-output">
        {t('Position id:', 'Id de cargo:')} <strong>{positionId ?? 'null'}</strong>
      </p>
    </div>
  );
}
