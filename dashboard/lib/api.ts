const BASE = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:8080";

async function get<T>(path: string): Promise<T> {
  const res = await fetch(`${BASE}${path}`, { cache: "no-store" });
  if (!res.ok) throw new Error(`API ${path} → ${res.status}`);
  return res.json() as Promise<T>;
}

// ── Analytics ─────────────────────────────────────────────────────────────────

export interface PipelineData {
  total: number;
  appointmentBookingRate: number;
  winRate: number;
  byStatus: { status: number; count: number }[];
  byScore:  { score: number;  count: number }[];
}

export interface CampaignStat {
  campaignId: string;
  campaignName: string;
  totalLeads: number;
  booked: number;
  won: number;
  stepCount: number;
}

export interface ActivityData {
  since: string;
  newLeads: number;
  activityBreakdown: { activityType: string; count: number }[];
}

export const getPipeline   = () => get<PipelineData>("/api/analytics/pipeline");
export const getCampaigns  = () => get<CampaignStat[]>("/api/analytics/campaigns");
export const getActivity   = (days = 7) => get<ActivityData>(`/api/analytics/activity?days=${days}`);

// ── Leads ─────────────────────────────────────────────────────────────────────

export interface Lead {
  id: string;
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  companyName: string | null;
  industry: number;
  status: number;
  score: number;
  aiScorePoints: number;
  source: string | null;
  createdAt: string;
  nextFollowUpAt: string | null;
}

export const getLeads = () => get<Lead[]>("/api/leads");

// ── Appointments ──────────────────────────────────────────────────────────────

export interface Appointment {
  id: string;
  leadId: string;
  lead: Lead | null;
  scheduledAt: string;
  durationMinutes: number;
  meetingUrl: string | null;
  isConfirmed: boolean;
  isCancelled: boolean;
  isCompleted: boolean;
}

export const getUpcomingAppointments = () =>
  get<Appointment[]>("/api/appointments/upcoming");

// ── Label helpers ─────────────────────────────────────────────────────────────

export const STATUS_LABELS: Record<number, string> = {
  0: "New", 1: "Contacted", 2: "Qualified", 3: "Appt Booked",
  4: "Appt Done", 5: "Proposal", 6: "Won", 7: "Lost", 8: "Unresponsive",
};

export const SCORE_LABELS: Record<number, string> = {
  0: "Cold", 1: "Warm", 2: "Hot", 3: "Urgent",
};

export const SCORE_COLORS: Record<number, string> = {
  0: "bg-gray-100 text-gray-600",
  1: "bg-blue-100 text-blue-700",
  2: "bg-orange-100 text-orange-700",
  3: "bg-red-100 text-red-700",
};

export const INDUSTRY_LABELS: Record<number, string> = {
  0: "Insurance", 1: "HVAC/Solar", 2: "Coaching", 3: "B2B Lead Gen",
  4: "Real Estate", 5: "SaaS", 99: "Other",
};
