"use client";

import { BarChart, Bar, XAxis, YAxis, Tooltip, ResponsiveContainer, Cell } from "recharts";
import { STATUS_LABELS } from "@/lib/api";

const COLORS = [
  "#94a3b8","#60a5fa","#34d399","#fbbf24",
  "#a78bfa","#f472b6","#4ade80","#f87171","#e2e8f0",
];

interface Props {
  data: { status: number; count: number }[];
}

export default function PipelineChart({ data }: Props) {
  const chartData = data.map(d => ({
    name: STATUS_LABELS[d.status] ?? `#${d.status}`,
    count: d.count,
    fill: COLORS[d.status] ?? "#94a3b8",
  }));

  return (
    <div className="bg-white rounded-xl border border-gray-200 p-5">
      <h3 className="text-sm font-semibold text-gray-700 mb-4">Pipeline by Status</h3>
      <ResponsiveContainer width="100%" height={220}>
        <BarChart data={chartData} barSize={32}>
          <XAxis dataKey="name" tick={{ fontSize: 11 }} />
          <YAxis allowDecimals={false} tick={{ fontSize: 11 }} />
          <Tooltip />
          <Bar dataKey="count" radius={[4, 4, 0, 0]}>
            {chartData.map((entry, i) => (
              <Cell key={i} fill={entry.fill} />
            ))}
          </Bar>
        </BarChart>
      </ResponsiveContainer>
    </div>
  );
}
