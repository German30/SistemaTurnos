import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  Appointment,
  AppointmentRequest,
  CheckInRequest,
  CheckInResponse,
  Clinic,
  ClinicRequest,
  ClinicSummary,
  DeriveRequest,
  Department,
  DepartmentRequest,
  JourneyActionRequest,
  NoShowRow,
  PagedResult,
  Patient,
  PatientRequest,
  PharmacyQueueItem,
  QueueEntry,
  ReportEnvelope,
  ReportFilter,
  ServicePoint,
  ServicePointRequest,
  ServiceTimeRow,
  Ticket,
  TicketJourney,
  TicketStatus,
  TicketTracking,
  WaitingRoom,
  WaitingTimeRow,
} from '../models/api';

/**
 * Cliente tipado de SistemaTurnos-Back. Un método por endpoint del
 * "Mapa de endpoints" del README del backend; sin lógica propia.
 */
@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiUrl;

  private q(obj: Record<string, string | number | boolean | undefined | null>): HttpParams {
    let p = new HttpParams();
    for (const [k, v] of Object.entries(obj)) {
      if (v !== undefined && v !== null && v !== '') p = p.set(k, String(v));
    }
    return p;
  }

  /* --------------------------------------------------------- catálogo -- */

  clinics(): Observable<Clinic[]> {
    return this.http.get<Clinic[]>(`${this.base}/clinics`);
  }
  createClinic(body: ClinicRequest): Observable<Clinic> {
    return this.http.post<Clinic>(`${this.base}/clinics`, body);
  }
  updateClinic(id: number, body: ClinicRequest): Observable<Clinic> {
    return this.http.put<Clinic>(`${this.base}/clinics/${id}`, body);
  }
  deleteClinic(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/clinics/${id}`);
  }

  departments(clinicId?: number): Observable<Department[]> {
    return this.http.get<Department[]>(`${this.base}/departments`, {
      params: this.q({ clinicId }),
    });
  }
  createDepartment(body: DepartmentRequest): Observable<Department> {
    return this.http.post<Department>(`${this.base}/departments`, body);
  }
  updateDepartment(id: number, body: DepartmentRequest): Observable<Department> {
    return this.http.put<Department>(`${this.base}/departments/${id}`, body);
  }
  deleteDepartment(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/departments/${id}`);
  }

  servicePoints(departmentId: number): Observable<ServicePoint[]> {
    return this.http.get<ServicePoint[]>(`${this.base}/departments/${departmentId}/service-points`);
  }
  servicePoint(id: number): Observable<ServicePoint> {
    return this.http.get<ServicePoint>(`${this.base}/service-points/${id}`);
  }
  createServicePoint(body: ServicePointRequest): Observable<ServicePoint> {
    return this.http.post<ServicePoint>(`${this.base}/service-points`, body);
  }
  updateServicePoint(id: number, body: ServicePointRequest): Observable<ServicePoint> {
    return this.http.put<ServicePoint>(`${this.base}/service-points/${id}`, body);
  }
  deleteServicePoint(id: number): Observable<void> {
    return this.http.delete<void>(`${this.base}/service-points/${id}`);
  }
  openServicePoint(id: number, staffUserId: number): Observable<ServicePoint> {
    return this.http.post<ServicePoint>(`${this.base}/service-points/${id}/open`, { staffUserId });
  }
  pauseServicePoint(id: number): Observable<ServicePoint> {
    return this.http.post<ServicePoint>(`${this.base}/service-points/${id}/pause`, {});
  }
  closeServicePoint(id: number): Observable<ServicePoint> {
    return this.http.post<ServicePoint>(`${this.base}/service-points/${id}/close`, {});
  }

  patients(query: string, page = 1, pageSize = 25): Observable<PagedResult<Patient>> {
    return this.http.get<PagedResult<Patient>>(`${this.base}/patients`, {
      params: this.q({ query, page, pageSize }),
    });
  }
  patient(id: number): Observable<Patient> {
    return this.http.get<Patient>(`${this.base}/patients/${id}`);
  }
  createPatient(body: PatientRequest): Observable<Patient> {
    return this.http.post<Patient>(`${this.base}/patients`, body);
  }
  updatePatient(id: number, body: PatientRequest): Observable<Patient> {
    return this.http.put<Patient>(`${this.base}/patients/${id}`, body);
  }

  appointments(patientId?: number, date?: string): Observable<Appointment[]> {
    return this.http.get<Appointment[]>(`${this.base}/appointments`, {
      params: this.q({ patientId, date }),
    });
  }
  appointmentByCode(code: string): Observable<Appointment> {
    return this.http.get<Appointment>(`${this.base}/appointments/by-code/${encodeURIComponent(code)}`);
  }
  createAppointment(body: AppointmentRequest): Observable<Appointment> {
    return this.http.post<Appointment>(`${this.base}/appointments`, body);
  }
  cancelAppointment(id: number): Observable<Appointment> {
    return this.http.post<Appointment>(`${this.base}/appointments/${id}/cancel`, {});
  }

  /* ----------------------------------------------------------- turnos -- */

  checkIn(body: CheckInRequest): Observable<CheckInResponse> {
    return this.http.post<CheckInResponse>(`${this.base}/check-in`, body);
  }
  tickets(opts: {
    status?: TicketStatus;
    clinicId?: number;
    departmentId?: number;
    date?: string;
    page?: number;
    pageSize?: number;
  }): Observable<PagedResult<Ticket>> {
    return this.http.get<PagedResult<Ticket>>(`${this.base}/tickets`, { params: this.q(opts) });
  }
  ticket(id: number): Observable<Ticket> {
    return this.http.get<Ticket>(`${this.base}/tickets/${id}`);
  }
  cancelTicket(id: number): Observable<Ticket> {
    return this.http.post<Ticket>(`${this.base}/tickets/${id}/cancel`, {});
  }
  track(code: string): Observable<TicketTracking> {
    return this.http.get<TicketTracking>(`${this.base}/tickets/track/${encodeURIComponent(code)}`);
  }

  /* ------------------------------------------------------------- cola -- */

  queue(departmentId: number): Observable<QueueEntry[]> {
    return this.http.get<QueueEntry[]>(`${this.base}/queue/departments/${departmentId}`);
  }
  callNext(departmentId: number, servicePointId: number): Observable<TicketJourney> {
    return this.http.post<TicketJourney>(`${this.base}/queue/departments/${departmentId}/call-next`, {
      servicePointId,
    });
  }
  recall(journeyId: number): Observable<TicketJourney> {
    return this.http.post<TicketJourney>(`${this.base}/queue/journeys/${journeyId}/recall`, {});
  }
  startJourney(journeyId: number): Observable<TicketJourney> {
    return this.http.post<TicketJourney>(`${this.base}/queue/journeys/${journeyId}/start`, {});
  }
  completeJourney(journeyId: number, body: JourneyActionRequest = { notes: null }): Observable<TicketJourney> {
    return this.http.post<TicketJourney>(`${this.base}/queue/journeys/${journeyId}/complete`, body);
  }
  absentJourney(journeyId: number): Observable<TicketJourney> {
    return this.http.post<TicketJourney>(`${this.base}/queue/journeys/${journeyId}/absent`, {});
  }
  derive(ticketId: number, body: DeriveRequest): Observable<Ticket> {
    return this.http.post<Ticket>(`${this.base}/queue/tickets/${ticketId}/derive`, body);
  }

  /* --------------------------------------------------------- farmacia -- */

  pharmacyInternal(departmentId: number): Observable<PharmacyQueueItem[]> {
    return this.http.get<PharmacyQueueItem[]>(`${this.base}/pharmacy/departments/${departmentId}/internal`);
  }
  pharmacyPublic(departmentId: number): Observable<PharmacyQueueItem[]> {
    return this.http.get<PharmacyQueueItem[]>(`${this.base}/pharmacy/departments/${departmentId}/public`);
  }
  pharmacyPreparing(journeyId: number): Observable<TicketJourney> {
    return this.http.post<TicketJourney>(`${this.base}/pharmacy/journeys/${journeyId}/preparing`, {});
  }
  pharmacyReady(journeyId: number): Observable<TicketJourney> {
    return this.http.post<TicketJourney>(`${this.base}/pharmacy/journeys/${journeyId}/ready`, {});
  }
  pharmacyDeliver(journeyId: number): Observable<TicketJourney> {
    return this.http.post<TicketJourney>(`${this.base}/pharmacy/journeys/${journeyId}/deliver`, {});
  }

  /* -------------------------------------------------------- pantallas -- */

  waitingRoom(departmentId: number): Observable<WaitingRoom> {
    return this.http.get<WaitingRoom>(`${this.base}/displays/departments/${departmentId}/waiting-room`);
  }
  clinicSummary(clinicId: number): Observable<ClinicSummary> {
    return this.http.get<ClinicSummary>(`${this.base}/displays/clinics/${clinicId}/summary`);
  }

  /* --------------------------------------------------------- reportes -- */

  waitingTimes(f: ReportFilter): Observable<ReportEnvelope<WaitingTimeRow>> {
    return this.http.get<ReportEnvelope<WaitingTimeRow>>(`${this.base}/reports/waiting-times`, {
      params: this.q({ ...f }),
    });
  }
  serviceTimes(f: ReportFilter): Observable<ReportEnvelope<ServiceTimeRow>> {
    return this.http.get<ReportEnvelope<ServiceTimeRow>>(`${this.base}/reports/service-times`, {
      params: this.q({ ...f }),
    });
  }
  noShow(f: ReportFilter): Observable<ReportEnvelope<NoShowRow>> {
    return this.http.get<ReportEnvelope<NoShowRow>>(`${this.base}/reports/no-show`, {
      params: this.q({ ...f }),
    });
  }
}
