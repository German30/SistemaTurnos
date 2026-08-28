/**
 * Contratos de la API SistemaTurnos-Back (ASP.NET Core 9).
 *
 * El backend serializa en camelCase y los enums como TEXTO
 * (`JsonStringEnumConverter`), así que aquí son uniones de string con el nombre
 * exacto del miembro C# — no números. Cambiarlos rompería el mapeo en silencio.
 */

/* --------------------------------------------------------------- enums -- */

export type StaffRole = 'Admin' | 'Reception' | 'Doctor' | 'Laboratory' | 'Pharmacy';

export type DepartmentKind = 'Reception' | 'Medical' | 'Laboratory' | 'Pharmacy' | 'Other';

export type PriorityLevel = 'Normal' | 'Preferential' | 'Urgency';

export type TicketStatus = 'Waiting' | 'Called' | 'InProgress' | 'Completed' | 'Absent' | 'Cancelled';

export type JourneyStatus =
  | 'Pending'
  | 'Called'
  | 'InProgress'
  | 'Completed'
  | 'Absent'
  | 'Skipped';

export type PharmacyStage = 'None' | 'Preparing' | 'Ready' | 'Delivered';

export type ServicePointStatus = 'Closed' | 'Open' | 'Paused';

export type IdentificationMethod = 'Document' | 'ManualSearch' | 'QrAppointment';

export type AppointmentStatus = 'Scheduled' | 'Used' | 'Cancelled' | 'Expired';

/* ---------------------------------------------------------------- auth -- */

export interface LoginRequest {
  email: string;
  password: string;
}

export interface RegisterStaffRequest {
  fullName: string;
  email: string;
  password: string;
  role: StaffRole;
  clinicId: number | null;
}

export interface StaffProfile {
  id: number;
  fullName: string;
  email: string;
  role: StaffRole;
  clinicId: number | null;
  isActive: boolean;
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: StaffProfile;
}

/* ------------------------------------------------------------- catálogo -- */

export interface Clinic {
  id: number;
  name: string;
  address: string | null;
  createdAt: string;
}
export interface ClinicRequest {
  name: string;
  address: string | null;
}

export interface Department {
  id: number;
  clinicId: number;
  name: string;
  codePrefix: string;
  kind: DepartmentKind;
  defaultServiceMinutes: number;
}
export interface DepartmentRequest {
  clinicId: number;
  name: string;
  codePrefix: string;
  kind: DepartmentKind;
  defaultServiceMinutes: number;
}

export interface ServicePoint {
  id: number;
  departmentId: number;
  name: string;
  isActive: boolean;
  status: ServicePointStatus;
  currentStaffUserId: number | null;
}
export interface ServicePointRequest {
  departmentId: number;
  name: string;
  isActive: boolean;
}

export interface Patient {
  id: number;
  documentId: string;
  firstName: string;
  lastName: string;
  phone: string | null;
  email: string | null;
  isPriority: boolean;
  createdAt: string;
}
export interface PatientRequest {
  documentId: string;
  firstName: string;
  lastName: string;
  phone: string | null;
  email: string | null;
  isPriority: boolean;
}

export interface Appointment {
  id: number;
  clinicId: number;
  patientId: number;
  departmentId: number;
  code: string;
  scheduledAt: string;
  status: AppointmentStatus;
}
export interface AppointmentRequest {
  clinicId: number;
  patientId: number;
  departmentId: number;
  scheduledAt: string;
}

/* --------------------------------------------------------------- turnos -- */

export interface TicketJourney {
  id: number;
  departmentId: number;
  departmentName: string;
  displayCode: string;
  sequence: number;
  status: JourneyStatus;
  priority: PriorityLevel;
  pharmacyStage: PharmacyStage;
  servicePointId: number | null;
  servicePointName: string | null;
  staffUserId: number | null;
  recallCount: number;
  calledAt: string | null;
  startedAt: string | null;
  endedAt: string | null;
  notes: string | null;
}

export interface Ticket {
  id: number;
  ticketCode: string;
  number: number;
  clinicId: number;
  patientId: number;
  patientName: string;
  priority: PriorityLevel;
  status: TicketStatus;
  isScheduled: boolean;
  scheduledAt: string | null;
  identificationMethod: IdentificationMethod;
  originTicketId: number | null;
  createdAt: string;
  closedAt: string | null;
  journey: TicketJourney[];
}

export interface CheckInRequest {
  method: IdentificationMethod;
  documentId: string | null;
  appointmentCode: string | null;
  departmentId: number | null;
  priorityRequested: boolean;
}

export interface CheckInResponse {
  ticket: Ticket;
  printCode: string;
  areaName: string;
  issuedAt: string;
  peopleAhead: number;
  estimatedWaitMinutes: number;
  trackingUrl: string;
  qrPayload: string;
}

export interface TicketTracking {
  ticketCode: string;
  maskedPatient: string;
  status: TicketStatus;
  currentArea: string;
  currentDisplayCode: string;
  currentStepStatus: JourneyStatus;
  peopleAhead: number;
  estimatedWaitMinutes: number;
  servicePointName: string | null;
}

/* ---------------------------------------------------------------- cola -- */

export interface QueueEntry {
  journeyId: number;
  ticketId: number;
  displayCode: string;
  maskedPatient: string;
  priority: PriorityLevel;
  status: JourneyStatus;
  isScheduled: boolean;
  waitedMinutes: number;
  score: number;
  position: number;
}

export interface CallNextRequest {
  servicePointId: number;
}

export interface DeriveRequest {
  targetDepartmentIds: number[];
  notes: string | null;
  priorityBump: number | null;
}

export interface JourneyActionRequest {
  notes: string | null;
}

/* ------------------------------------------------------------- farmacia -- */

export interface PharmacyQueueItem {
  journeyId: number;
  ticketId: number;
  displayCode: string;
  maskedPatient: string;
  stage: PharmacyStage;
  priority: PriorityLevel;
  waitedMinutes: number;
  createdAt: string;
}

/* ------------------------------------------------------------- pantallas -- */

export interface NowServingItem {
  displayCode: string;
  servicePointName: string;
  maskedPatient: string;
  calledAt: string;
}

export interface WaitingRoom {
  departmentId: number;
  departmentName: string;
  nowServing: NowServingItem[];
  lastCalls: NowServingItem[];
  waiting: number;
  voice: string;
  volume: number;
  locale: string;
}

export interface ClinicSummaryItem {
  departmentId: number;
  departmentName: string;
  codePrefix: string;
  waiting: number;
  inProgress: number;
  lastCalledCode: string | null;
}

export interface ClinicSummary {
  clinicId: number;
  clinicName: string;
  generatedAt: string;
  departments: ClinicSummaryItem[];
}

/* ------------------------------------------------------------- reportes -- */

export interface ReportFilter {
  from?: string;
  to?: string;
  clinicId?: number;
  departmentId?: number;
}

export interface WaitingTimeRow {
  departmentId: number;
  departmentName: string;
  sampleSize: number;
  avgWaitMinutes: number;
  medianWaitMinutes: number;
  maxWaitMinutes: number;
}

export interface ServiceTimeRow {
  departmentId: number;
  departmentName: string;
  staffUserId: number | null;
  staffName: string | null;
  sampleSize: number;
  avgServiceMinutes: number;
  maxServiceMinutes: number;
}

export interface NoShowRow {
  departmentId: number;
  departmentName: string;
  staffUserId: number | null;
  staffName: string | null;
  total: number;
  absent: number;
  noShowRate: number;
}

export interface ReportEnvelope<T> {
  from: string;
  to: string;
  rows: T[];
}

/* --------------------------------------------------------------- paging -- */

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  total: number;
  totalPages: number;
}

/* ---------------------------------------------------- evento tiempo real -- */

export interface RealtimeTicketEvent {
  type: string;
  clinicId: number;
  departmentId: number;
  journeyId: number;
  ticketId: number;
  displayCode: string;
  maskedPatient: string;
  status: JourneyStatus;
  servicePointName: string | null;
  departmentName: string | null;
  ttsText: string;
  voice: string;
  volume: number;
  timestamp: string;
}
