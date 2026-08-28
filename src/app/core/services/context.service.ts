import { Injectable, computed, effect, inject, signal } from '@angular/core';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { ApiService } from './api.service';
import { AuthService } from './auth.service';
import { Clinic, Department } from '../models/api';

const KEY = 'turnos.context';

interface StoredContext {
  clinicId: number | null;
  departmentId: number | null;
  servicePointId: number | null;
}

function readStored(): StoredContext {
  try {
    const raw = localStorage.getItem(KEY);
    if (raw) return JSON.parse(raw) as StoredContext;
  } catch {
    /* sin almacenamiento */
  }
  return { clinicId: null, departmentId: null, servicePointId: null };
}

/**
 * "Dónde estoy trabajando": sede, área y puesto activos. La cola, la farmacia y
 * las pantallas dependen de este contexto; el selector vive en la barra de la
 * consola. Se persiste porque un puesto no cambia de turno en turno.
 */
@Injectable({ providedIn: 'root' })
export class ContextService {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);

  readonly clinics = signal<Clinic[]>([]);
  readonly departments = signal<Department[]>([]);
  readonly loaded = signal(false);

  private readonly stored = readStored();
  readonly clinicId = signal<number | null>(this.stored.clinicId);
  readonly departmentId = signal<number | null>(this.stored.departmentId);
  readonly servicePointId = signal<number | null>(this.stored.servicePointId);

  readonly clinic = computed(() => this.clinics().find((c) => c.id === this.clinicId()) ?? null);
  readonly department = computed(
    () => this.departments().find((d) => d.id === this.departmentId()) ?? null,
  );
  readonly clinicDepartments = computed(() =>
    this.departments().filter((d) => d.clinicId === this.clinicId()),
  );

  constructor() {
    effect(() => {
      const snapshot: StoredContext = {
        clinicId: this.clinicId(),
        departmentId: this.departmentId(),
        servicePointId: this.servicePointId(),
      };
      try {
        localStorage.setItem(KEY, JSON.stringify(snapshot));
      } catch {
        /* la selección no persistirá */
      }
    });
  }

  /** Carga sedes y áreas una vez por sesión de consola. */
  load(): void {
    if (this.loaded()) return;
    forkJoin({
      clinics: this.api.clinics().pipe(catchError(() => of([] as Clinic[]))),
      departments: this.api.departments().pipe(catchError(() => of([] as Department[]))),
    }).subscribe(({ clinics, departments }) => {
      this.clinics.set(clinics);
      this.departments.set(departments);
      this.loaded.set(true);

      // Elección inicial sensata: la sede del usuario o la primera; un área de esa sede.
      if (this.clinicId() == null) {
        this.clinicId.set(this.auth.session()?.clinicId ?? clinics[0]?.id ?? null);
      }
      if (this.departmentId() == null || !departments.some((d) => d.id === this.departmentId())) {
        const first = departments.find((d) => d.clinicId === this.clinicId());
        this.departmentId.set(first?.id ?? null);
      }
    });
  }

  setClinic(id: number | null): void {
    this.clinicId.set(id);
    const first = this.departments().find((d) => d.clinicId === id);
    this.departmentId.set(first?.id ?? null);
    this.servicePointId.set(null);
  }
  setDepartment(id: number | null): void {
    this.departmentId.set(id);
    this.servicePointId.set(null);
  }
  setServicePoint(id: number | null): void {
    this.servicePointId.set(id);
  }
}
