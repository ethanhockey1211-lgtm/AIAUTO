import { getLeads, STATUS_LABELS, SCORE_LABELS, SCORE_COLORS, INDUSTRY_LABELS } from "@/lib/api";
import { format } from "date-fns";

export const revalidate = 30;

const STATUS_BADGE: Record<number, string> = {
  0: "bg-gray-100 text-gray-600",
  1: "bg-blue-100 text-blue-700",
  2: "bg-cyan-100 text-cyan-700",
  3: "bg-green-100 text-green-700",
  4: "bg-teal-100 text-teal-700",
  5: "bg-purple-100 text-purple-700",
  6: "bg-emerald-100 text-emerald-700",
  7: "bg-red-100 text-red-700",
  8: "bg-yellow-100 text-yellow-700",
};

export default async function LeadsPage() {
  const leads = await getLeads().catch(() => [] as Awaited<ReturnType<typeof getLeads>>);

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-2xl font-bold">Leads</h1>
        <span className="text-sm text-gray-500">{leads.length} total</span>
      </div>

      <div className="bg-white rounded-xl border border-gray-200 overflow-hidden">
        <table className="w-full text-sm">
          <thead className="bg-gray-50 border-b border-gray-200">
            <tr>
              {["Name", "Email", "Company", "Industry", "Status", "Score", "AI pts", "Created"].map(h => (
                <th key={h} className="px-4 py-3 text-left text-xs font-semibold text-gray-500 uppercase tracking-wide">
                  {h}
                </th>
              ))}
            </tr>
          </thead>
          <tbody className="divide-y divide-gray-100">
            {leads.length === 0 && (
              <tr>
                <td colSpan={8} className="px-4 py-8 text-center text-gray-400">
                  No leads yet. Import a CSV or create one via the API.
                </td>
              </tr>
            )}
            {leads.map(lead => (
              <tr key={lead.id} className="hover:bg-gray-50 transition-colors">
                <td className="px-4 py-3 font-medium">
                  {lead.firstName} {lead.lastName}
                </td>
                <td className="px-4 py-3 text-gray-600">{lead.email}</td>
                <td className="px-4 py-3 text-gray-600">{lead.companyName ?? "—"}</td>
                <td className="px-4 py-3 text-gray-500 text-xs">
                  {INDUSTRY_LABELS[lead.industry] ?? lead.industry}
                </td>
                <td className="px-4 py-3">
                  <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${STATUS_BADGE[lead.status] ?? "bg-gray-100"}`}>
                    {STATUS_LABELS[lead.status] ?? lead.status}
                  </span>
                </td>
                <td className="px-4 py-3">
                  <span className={`px-2 py-0.5 rounded-full text-xs font-medium ${SCORE_COLORS[lead.score] ?? "bg-gray-100"}`}>
                    {SCORE_LABELS[lead.score] ?? lead.score}
                  </span>
                </td>
                <td className="px-4 py-3 text-center font-mono text-xs">
                  {lead.aiScorePoints > 0 ? lead.aiScorePoints : "—"}
                </td>
                <td className="px-4 py-3 text-gray-500 text-xs">
                  {format(new Date(lead.createdAt), "MMM d, yyyy")}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </div>
  );
}
