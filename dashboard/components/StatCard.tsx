interface Props {
  label: string;
  value: string | number;
  sub?: string;
  accent?: string; // tailwind text colour class
}

export default function StatCard({ label, value, sub, accent = "text-brand-600" }: Props) {
  return (
    <div className="bg-white rounded-xl border border-gray-200 p-5">
      <p className="text-xs text-gray-500 uppercase tracking-wide">{label}</p>
      <p className={`text-3xl font-bold mt-1 ${accent}`}>{value}</p>
      {sub && <p className="text-xs text-gray-400 mt-1">{sub}</p>}
    </div>
  );
}
