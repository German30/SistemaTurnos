import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ApiService } from '../../../core/services/api.service';
import { ContextService } from '../../../core/services/context.service';
import { ToastService } from '../../../core/services/toast.service';
import { describeHttpError } from '../../../core/interceptors/error-interceptor';
import { Icon } from '../../../shared/ui/icon';
import { CheckInResponse, IdentificationMethod } from '../../../core/models/api';
import { fmtWait } from '../../../shared/util/format';
import { areaKey } from '../../../shared/util/labels';

@Component({
  selector: 'app-recepcion',
  standalone: true,
  imports: [FormsModule, RouterLink, DatePipe, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './recepcion.html',
  styleUrl: './recepcion.scss',
})
export class Recepcion {
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);
  protected readonly ctx = inject(ContextService);
  protected readonly fmtWait = fmtWait;

  protected readonly method = signal<IdentificationMethod>('Document');
  protected documentId = '';
  protected appointmentCode = '';
  protected departmentId: number | null = null;
  protected priorityRequested = false;

  protected readonly loading = signal(false);
  protected readonly result = signal<CheckInResponse | null>(null);

  protected readonly methods: { key: IdentificationMethod; label: string; icon: string }[] = [
    { key: 'Document', label: 'Documento', icon: 'idCard' },
    { key: 'ManualSearch', label: 'Búsqueda manual', icon: 'search' },
    { key: 'QrAppointment', label: 'QR de cita', icon: 'qr' },
  ];

  protected readonly resultArea = computed(() =>
    areaKey(null, this.result()?.areaName ?? ''),
  );

  protected readonly walkInDepartments = computed(() => this.ctx.clinicDepartments());

  protected readonly valid = computed(() => {
    if (this.method() === 'QrAppointment') return this.appointmentCode.trim().length > 0;
    return this.documentId.trim().length > 0 && this.departmentId != null;
  });

  protected setMethod(m: IdentificationMethod): void {
    this.method.set(m);
    this.result.set(null);
  }

  protected submit(): void {
    if (this.loading() || !this.valid()) return;
    this.loading.set(true);
    this.result.set(null);

    const isQr = this.method() === 'QrAppointment';
    this.api
      .checkIn({
        method: this.method(),
        documentId: isQr ? null : this.documentId.trim(),
        appointmentCode: isQr ? this.appointmentCode.trim() : null,
        departmentId: isQr ? null : this.departmentId,
        priorityRequested: this.priorityRequested,
      })
      .subscribe({
        next: (res) => {
          this.loading.set(false);
          this.result.set(res);
          this.toast.success(`Turno ${res.printCode} emitido para ${res.areaName}.`);
          this.documentId = '';
          this.appointmentCode = '';
          this.priorityRequested = false;
        },
        error: (err) => {
          this.loading.set(false);
          this.toast.error(describeHttpError(err, 'No fue posible registrar el check-in.'));
        },
      });
  }

  protected newCheckIn(): void {
    this.result.set(null);
  }

  protected print(): void {
    window.print();
  }
}
