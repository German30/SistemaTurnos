import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { ApiService } from '../../../core/services/api.service';
import { ContextService } from '../../../core/services/context.service';
import { ToastService } from '../../../core/services/toast.service';
import { describeHttpError } from '../../../core/interceptors/error-interceptor';
import { Icon } from '../../../shared/ui/icon';
import { Appointment, Patient } from '../../../core/models/api';
import { fmtDateTime } from '../../../shared/util/format';
import { toLocalIso } from '../../../shared/util/format';
import { appointmentStatusLabel } from '../../../shared/util/labels';

@Component({
  selector: 'app-citas',
  standalone: true,
  imports: [FormsModule, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './citas.html',
})
export class Citas {
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);
  protected readonly ctx = inject(ContextService);

  protected readonly fmtDateTime = fmtDateTime;
  protected readonly statusLabel = appointmentStatusLabel;
  protected readonly statusMark: Record<string, string> = {
    Scheduled: 'marca-info',
    Used: 'marca-ok',
    Cancelled: 'marca-danger',
    Expired: 'marca-warn',
  };

  protected date = new Date().toISOString().slice(0, 10);
  protected readonly loading = signal(false);
  protected readonly rows = signal<Appointment[]>([]);
  protected readonly patients = signal<Patient[]>([]);

  protected readonly creating = signal(false);
  protected readonly saving = signal(false);
  protected patientQuery = '';
  protected patientId: number | null = null;
  protected departmentId: number | null = null;
  protected scheduledAt = '';

  protected readonly patientName = computed(
    () => this.patients().find((p) => p.id === this.patientId)?.lastName ?? '',
  );
  protected readonly departments = computed(() => this.ctx.clinicDepartments());

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.api
      .appointments(undefined, this.date)
      .pipe(catchError(() => of([] as Appointment[])))
      .subscribe((list) => {
        this.loading.set(false);
        this.rows.set(list);
      });
  }

  protected searchPatients(): void {
    const q = this.patientQuery.trim();
    if (q.length < 2) {
      this.patients.set([]);
      return;
    }
    this.api
      .patients(q, 1, 8)
      .pipe(catchError(() => of(null)))
      .subscribe((res) => this.patients.set(res?.items ?? []));
  }
  protected pickPatient(p: Patient): void {
    this.patientId = p.id;
    this.patientQuery = `${p.lastName}, ${p.firstName} · ${p.documentId}`;
    this.patients.set([]);
  }

  protected startCreate(): void {
    this.creating.set(true);
    this.patientQuery = '';
    this.patientId = null;
    this.departmentId = this.ctx.departmentId();
    this.scheduledAt = '';
  }
  protected cancelCreate(): void {
    this.creating.set(false);
  }

  protected save(): void {
    const clinicId = this.ctx.clinicId();
    if (clinicId == null || this.patientId == null || this.departmentId == null || !this.scheduledAt) {
      this.toast.error('Elegí sede, paciente, área y fecha/hora.');
      return;
    }
    this.saving.set(true);
    this.api
      .createAppointment({
        clinicId,
        patientId: this.patientId,
        departmentId: this.departmentId,
        scheduledAt: toLocalIso(this.scheduledAt),
      })
      .subscribe({
        next: (a) => {
          this.saving.set(false);
          this.creating.set(false);
          this.toast.success(`Cita ${a.code} agendada.`);
          this.load();
        },
        error: (err) => {
          this.saving.set(false);
          this.toast.error(describeHttpError(err, 'No fue posible agendar la cita.'));
        },
      });
  }

  protected cancel(a: Appointment): void {
    this.api.cancelAppointment(a.id).subscribe({
      next: () => {
        this.toast.success(`Cita ${a.code} cancelada.`);
        this.load();
      },
      error: (err) => this.toast.error(describeHttpError(err, 'No fue posible cancelar la cita.')),
    });
  }
}
