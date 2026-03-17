import { getUpcomingAppointments } from "@/lib/api";
import { format } from "date-fns";

export const revalidate = 30;

export default async function AppointmentsPage() {
  const appointments = await getUpcomingAppointments().catch(
    () => [] as Awaited<ReturnType<typeof getUpcomingAppointments>>
  );

  return (
    <div>
      <div className="flex items-center justify-between mb-6">
        <h1 className="text-2xl font-bold">Upcoming Appointments</h1>
        <span className="text-sm text-gray-500">Next 7 days · {appointments.length} scheduled</span>
      </div>

      {appointments.length === 0 && (
        <div className="bg-white rounded-xl border border-gray-200 p-8 text-center text-gray-400">
          No upcoming appointments. Book via <code className="text-xs bg-gray-100 px-1 rounded">POST /api/appointments</code>
          {" "}or connect Cal.com / Calendly.
        </div>
      )}

      <div className="space-y-3">
        {appointments.map(appt => {
          const lead = appt.lead;
          const scheduledAt = new Date(appt.scheduledAt);

          return (
            <div
              key={appt.id}
              className="bg-white rounded-xl border border-gray-200 p-5 flex items-center gap-5"
            >
              {/* Date block */}
              <div className="shrink-0 w-14 text-center">
                <div className="text-xs text-gray-400 uppercase">
                  {format(scheduledAt, "MMM")}
                </div>
                <div className="text-2xl font-bold text-brand-600 leading-none">
                  {format(scheduledAt, "d")}
                </div>
                <div className="text-xs text-gray-500 mt-0.5">
                  {format(scheduledAt, "EEE")}
                </div>
              </div>

              {/* Divider */}
              <div className="w-px h-12 bg-gray-200 shrink-0" />

              {/* Details */}
              <div className="flex-1 min-w-0">
                <p className="font-semibold text-gray-800 truncate">
                  {lead ? `${lead.firstName} ${lead.lastName}` : "Unknown Lead"}
                </p>
                {lead?.companyName && (
                  <p className="text-xs text-gray-500">{lead.companyName}</p>
                )}
                <p className="text-sm text-gray-500 mt-0.5">
                  {format(scheduledAt, "h:mm a")} · {appt.durationMinutes} min
                </p>
              </div>

              {/* Status + actions */}
              <div className="shrink-0 flex flex-col items-end gap-2">
                {appt.isCompleted ? (
                  <span className="px-2 py-0.5 rounded-full text-xs bg-emerald-100 text-emerald-700">Completed</span>
                ) : appt.isConfirmed ? (
                  <span className="px-2 py-0.5 rounded-full text-xs bg-blue-100 text-blue-700">Confirmed</span>
                ) : (
                  <span className="px-2 py-0.5 rounded-full text-xs bg-yellow-100 text-yellow-700">Pending</span>
                )}
                {appt.meetingUrl && (
                  <a
                    href={appt.meetingUrl}
                    target="_blank"
                    rel="noopener noreferrer"
                    className="text-xs text-brand-600 hover:underline"
                  >
                    Join meeting ↗
                  </a>
                )}
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}
