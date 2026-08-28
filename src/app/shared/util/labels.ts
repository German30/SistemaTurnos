import {
  AppointmentStatus,
  DepartmentKind,
  IdentificationMethod,
  JourneyStatus,
  PharmacyStage,
  PriorityLevel,
  ServicePointStatus,
  TicketStatus,
} from '../../core/models/api';

export type AreaKey = 'reception' | 'medical' | 'lab' | 'pharmacy' | 'other';

/** Mapea el tipo de área (o su nombre) a la clave de tinta de señalización. */
export function areaKey(kind: DepartmentKind | null | undefined, name = ''): AreaKey {
  switch (kind) {
    case 'Reception':
      return 'reception';
    case 'Medical':
      return 'medical';
    case 'Laboratory':
      return 'lab';
    case 'Pharmacy':
      return 'pharmacy';
    case 'Other':
      return 'other';
    default:
      break;
  }
  const n = name.toLowerCase();
  if (n.includes('recep')) return 'reception';
  if (n.includes('lab')) return 'lab';
  if (n.includes('farmac')) return 'pharmacy';
  if (n.includes('medic') || n.includes('consult')) return 'medical';
  return 'other';
}

/** Deriva la clave de tinta desde un código de turno tipo "MED-042". */
export function areaKeyFromCode(code: string | null | undefined): AreaKey {
  const prefix = (code ?? '').split('-')[0].toUpperCase();
  if (prefix.startsWith('REC')) return 'reception';
  if (prefix.startsWith('LAB')) return 'lab';
  if (prefix.startsWith('FAR')) return 'pharmacy';
  if (prefix.startsWith('MED')) return 'medical';
  return 'other';
}

export const departmentKindLabel: Record<DepartmentKind, string> = {
  Reception: 'Recepción',
  Medical: 'Atención médica',
  Laboratory: 'Laboratorio',
  Pharmacy: 'Farmacia',
  Other: 'Otra',
};

export const priorityLabel: Record<PriorityLevel, string> = {
  Normal: 'Normal',
  Preferential: 'Preferente',
  Urgency: 'Urgencia',
};
export const priorityClass: Record<PriorityLevel, string> = {
  Normal: 'p-normal',
  Preferential: 'p-preferential',
  Urgency: 'p-urgency',
};

export const ticketStatusLabel: Record<TicketStatus, string> = {
  Waiting: 'En espera',
  Called: 'Llamado',
  InProgress: 'En atención',
  Completed: 'Finalizado',
  Absent: 'Ausente',
  Cancelled: 'Anulado',
};
export const ticketStatusMark: Record<TicketStatus, string> = {
  Waiting: 'marca-espera',
  Called: 'marca-info',
  InProgress: 'marca-area',
  Completed: 'marca-ok',
  Absent: 'marca-warn',
  Cancelled: 'marca-danger',
};

export const journeyStatusLabel: Record<JourneyStatus, string> = {
  Pending: 'Pendiente',
  Called: 'Llamado',
  InProgress: 'En atención',
  Completed: 'Finalizado',
  Absent: 'Ausente',
  Skipped: 'Omitido',
};
export const journeyStatusMark: Record<JourneyStatus, string> = {
  Pending: 'marca-espera',
  Called: 'marca-info',
  InProgress: 'marca-area',
  Completed: 'marca-ok',
  Absent: 'marca-warn',
  Skipped: 'marca-espera',
};

export const pharmacyStageLabel: Record<PharmacyStage, string> = {
  None: '—',
  Preparing: 'Preparando',
  Ready: 'Lista para retirar',
  Delivered: 'Entregada',
};

export const servicePointStatusLabel: Record<ServicePointStatus, string> = {
  Closed: 'Cerrado',
  Open: 'Abierto',
  Paused: 'En pausa',
};
export const servicePointStatusMark: Record<ServicePointStatus, string> = {
  Closed: 'marca-espera',
  Open: 'marca-ok',
  Paused: 'marca-warn',
};

export const identificationMethodLabel: Record<IdentificationMethod, string> = {
  Document: 'Documento',
  ManualSearch: 'Búsqueda manual',
  QrAppointment: 'QR de cita',
};

export const appointmentStatusLabel: Record<AppointmentStatus, string> = {
  Scheduled: 'Agendada',
  Used: 'Utilizada',
  Cancelled: 'Cancelada',
  Expired: 'Vencida',
};
