import { getPipeline, getActivity, SCORE_LABELS, SCORE_COLORS } from "@/lib/api";
import StatCard from "@/components/StatCard";
import PipelineChart from "@/components/PipelineChart";
import ActivityChart from "@/components/ActivityChart";

export const revalidate = 60; // refresh every 60s

export default async function DashboardPage() {
  const [pipeline, activity] = await Promise.all([
    getPipeline().catch(() => null),
    getActivity(7).catch(() => null),
  ]);

  return (
    <div>
      <h1 className="text-2xl font-bold mb-6">Dashboard</h1>

      {/* Stat cards */}
      <div className="grid grid-cols-2 lg:grid-cols-4 gap-4 mb-8">
        <StatCard
          label="Total Leads"
          value={pipeline?.total ?? "—"}
        />
        <StatCard
          label="Booking Rate"
          value={pipeline ? `${pipeline.appointmentBookingRate}%` : "—"}
          sub="leads → booked appt"
          accent="text-green-600"
        />
        <StatCard
          label="Win Rate"
          value={pipeline ? `${pipeline.winRate}%` : "—"}
          sub="leads → won"
          accent="text-purple-600"
        />
        <StatCard
          label="New Leads (7d)"
          value={activity?.newLeads ?? "—"}
          accent="text-orange-500"
        />
      </div>

      {/* Score breakdown pills */}
      {pipeline && (
        <div className="bg-white rounded-xl border border-gray-200 p-5 mb-8">
          <h3 className="text-sm font-semibold text-gray-700 mb-3">Leads by AI Score</h3>
          <div className="flex flex-wrap gap-3">
            {pipeline.byScore.map(s => (
              <span
                key={s.score}
                className={`px-3 py-1 rounded-full text-sm font-medium ${SCORE_COLORS[s.score] ?? "bg-gray-100 text-gray-600"}`}
              >
                {SCORE_LABELS[s.score] ?? s.score}: {s.count}
              </span>
            ))}
          </div>
        </div>
      )}

      {/* Charts */}
      <div className="grid grid-cols-1 lg:grid-cols-2 gap-6">
        {pipeline && <PipelineChart data={pipeline.byStatus} />}
        {activity  && <ActivityChart data={activity.activityBreakdown} />}
      </div>
    </div>
  );
}
