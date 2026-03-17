import { getCampaigns } from "@/lib/api";

export const revalidate = 60;

export default async function CampaignsPage() {
  const campaigns = await getCampaigns().catch(() => [] as Awaited<ReturnType<typeof getCampaigns>>);

  return (
    <div>
      <h1 className="text-2xl font-bold mb-6">Campaigns</h1>

      {campaigns.length === 0 && (
        <div className="bg-white rounded-xl border border-gray-200 p-8 text-center text-gray-400">
          No active campaigns. Create one via <code className="text-xs bg-gray-100 px-1 rounded">POST /api/campaigns</code>.
        </div>
      )}

      <div className="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-5">
        {campaigns.map(c => {
          const bookingRate = c.totalLeads > 0
            ? Math.round((c.booked / c.totalLeads) * 100)
            : 0;
          const winRate = c.totalLeads > 0
            ? Math.round((c.won / c.totalLeads) * 100)
            : 0;

          return (
            <div key={c.campaignId} className="bg-white rounded-xl border border-gray-200 p-5">
              <div className="flex items-start justify-between mb-3">
                <h3 className="font-semibold text-gray-800 leading-tight">{c.campaignName}</h3>
                <span className="text-xs bg-blue-50 text-blue-600 px-2 py-0.5 rounded-full ml-2 shrink-0">
                  {c.stepCount} steps
                </span>
              </div>

              <div className="grid grid-cols-2 gap-3 mt-4">
                <Metric label="Total Leads" value={c.totalLeads} />
                <Metric label="Booked" value={c.booked} />
                <Metric label="Booking Rate" value={`${bookingRate}%`} accent="text-green-600" />
                <Metric label="Win Rate" value={`${winRate}%`} accent="text-purple-600" />
              </div>

              {/* Simple progress bar */}
              <div className="mt-4">
                <div className="flex justify-between text-xs text-gray-400 mb-1">
                  <span>Booking rate</span>
                  <span>{bookingRate}%</span>
                </div>
                <div className="h-1.5 bg-gray-100 rounded-full">
                  <div
                    className="h-1.5 bg-brand-500 rounded-full transition-all"
                    style={{ width: `${Math.min(bookingRate, 100)}%` }}
                  />
                </div>
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}

function Metric({ label, value, accent = "text-gray-800" }: { label: string; value: string | number; accent?: string }) {
  return (
    <div>
      <p className="text-xs text-gray-400">{label}</p>
      <p className={`text-lg font-bold ${accent}`}>{value}</p>
    </div>
  );
}
