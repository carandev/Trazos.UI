import {
  BarChart,
  Card,
  LineChart,
  SelectInput,
  TabItem,
  Tabs,
  Timeline,
  TimelineItem,
  formatMoney,
  type BarChartMode,
  type ChartSeries,
} from '@carandev/trazos-ui';
import { useState } from 'react';
import { Demo } from '../Demo';

// Fictitious data.
const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
const m = (list: number[]) => list.map((value) => value * 1_000_000);

const payroll: ChartSeries[] = [
  { key: '2020', name: '2020', points: m([150, 151, 149, 140, 138, 142, 145, 147, 150, 152, 154, 190]) },
  { key: '2021', name: '2021', points: m([158, 160, 161, 163, 165, 166, 168, 170, 171, 173, 175, 210]) },
  { key: '2022', name: '2022', points: m([168, 170, 171, 173, 175, 178, 177, 180, 182, 184, 186, 222]) },
  { key: '2023', name: '2023', points: m([182, 184, 183, 186, 188, 190, 189, 191, 192, 194, 196, 231]) },
  { key: '2024', name: '2024', points: m([195, 197, 196, 199, 201, 203, 204, 205, 207, 209, 211, 248]) },
  { key: '2025', name: '2025', points: m([210, 212, 214, 215, 218, 220, 219, 222, 224, 226, 229, 268]) },
  {
    key: '2026',
    name: '2026',
    points: [...m([226, 229, 231, 233]), { value: 140_000_000, partial: true, note: 'Month in progress' }],
  },
];

const money = (value: number) => formatMoney(value, { currency: 'COP', locale: 'es-CO' });

export function LineChartPage() {
  return (
    <>
      <Demo
        title="Seven years, one emphasized"
        description="Hover or focus the chart and use the arrow keys. The month in progress is partial."
        code={`<LineChart title="Payroll cost per month" categories={months} series={series}\n  emphasizedKeys={['2026']} axisPrefix="$ " valueFormat={money} />`}
      >
        <LineChart
          title="Payroll cost per month"
          categories={months}
          series={payroll}
          emphasizedKeys={['2026', '2025']}
          locale="es-CO"
          axisPrefix="$ "
          valueFormat={money}
        />
      </Demo>
      <Demo title="Gap, fitted axis, loading and empty">
        <div className="pg-stack">
          <LineChart
            title="Active employees"
            categories={months}
            series={[{ key: 'a', name: 'Active', points: [412, 415, 418, null, 421, 425, 430, 428, 433, 436, 440, 444] }]}
            includeZero={false}
            height={200}
          />
          <LineChart title="Loading" categories={months} series={payroll} loading height={160} />
          <LineChart title="Nothing yet" categories={months} series={[]} />
        </div>
      </Demo>
    </>
  );
}

const pay: ChartSeries[] = [
  { key: 'salary', name: 'Salary', points: m([2100, 2280, 2460, 2650]) },
  { key: 'overtime', name: 'Overtime', points: m([180, 210, 195, 240]) },
  { key: 'bonuses', name: 'Bonuses', points: m([240, 260, 300, 320]) },
];

export function BarChartPage() {
  const [mode, setMode] = useState<BarChartMode>('grouped');
  return (
    <>
      <Demo title="Modes" description={`Mode: ${mode}`}>
        <div className="pg-stack">
          <SelectInput<BarChartMode>
            label="Mode"
            value={mode}
            onValueChange={setMode}
            options={[
              { value: 'grouped', label: 'Grouped' },
              { value: 'stacked', label: 'Stacked' },
              { value: 'stackedPercent', label: 'Stacked to 100 %' },
            ]}
          />
          <BarChart
            title="What the payroll paid"
            mode={mode}
            categories={['2022', '2023', '2024', '2025']}
            series={pay}
            locale="es-CO"
            axisPrefix="$ "
            valueFormat={money}
            referenceValue={mode === 'stackedPercent' ? 80 : undefined}
            referenceLabel="80 %"
          />
        </div>
      </Demo>
      <Demo title="Horizontal ranking with long names">
        <BarChart
          title="Overtime hours by department"
          orientation="horizontal"
          categories={['Plant operations and logistics', 'Customer service', 'Maintenance', 'Administration and finance', 'Sales']}
          series={[{ key: 'h', name: 'Hours', points: [1240, 860, 640, 210, 180] }]}
          axisSuffix=" h"
          referenceValue={1000}
          referenceLabel="Monthly cap"
        />
      </Demo>
    </>
  );
}

export function ChartsInContainersPage() {
  return (
    <Demo
      title="Inside a Card and contained Tabs"
      description="The tooltip and an open select near the end of the panel must not be clipped."
    >
      <Card title="Payroll dashboard">
        <Tabs variant="contained">
          <TabItem title="Cost">
            <LineChart title="Payroll cost per month" hideTitle categories={months} series={payroll.slice(-3)} height={220} />
            <SelectInput
              label="Year"
              options={['2024', '2025', '2026'].map((year) => ({ value: year, label: year }))}
            />
          </TabItem>
          <TabItem title="Contracts">
            <BarChart
              title="Contracts"
              categories={['2022', '2023', '2024', '2025', '2026']}
              series={[
                { key: 's', name: 'Started', points: [48, 61, 57, 70, { value: 32, partial: true }] },
                { key: 'e', name: 'Ended', points: [39, 44, 52, 58, { value: 20, partial: true }] },
              ]}
            />
          </TabItem>
        </Tabs>
      </Card>
    </Demo>
  );
}

export function TimelinePage() {
  return (
    <Demo title="Work history, grouped by year">
      <Timeline label="Work history" groupByYear locale="es-CO">
        <TimelineItem start="2019-03-01" end="2021-12-31" title="Fixed-term contract" tone="gold">
          Payroll assistant
        </TimelineItem>
        <TimelineItem start="2022-02-09" ongoing title="Permanent contract" tone="olive">
          Payroll analyst
        </TimelineItem>
        <TimelineItem start="2022-08-16" end="2022-08-30" title="Vacation" tone="lavender" />
        <TimelineItem start="2024-07-01" title="Salary change" tone="sky">
          $ 4.200.000 → $ 4.650.000
        </TimelineItem>
      </Timeline>
    </Demo>
  );
}
