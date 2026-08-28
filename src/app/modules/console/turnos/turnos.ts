import { ChangeDetectionStrategy, Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { ApiService } from '../../../core/services/api.service';
import { AccessService } from '../../../core/services/access.service';
import { ContextService } from '../../../core/services/context.service';
import { ToastService } from '../../../core/services/toast.service';
import { describeHttpError } from '../../../core/interceptors/error-interceptor';
import { Icon } from '../../../shared/ui/icon';
import { ConfirmDialog } from '../../../shared/ui/confirm-dialog';
import { PagedResult, Ticket, TicketStatus } from '../../../core/models/api';
import { fmtDateTime, fmtTime } from '../../../shared/util/format';
import {
  areaKeyFromCode,
  identificationMethodLabel,
  journeyStatusLabel,
  journeyStatusMark,
  priorityClass,
  priorityLabel,
  ticketStatusLabel,
  ticketStatusMark,
} from '../../../shared/util/labels';

const STATUS_OPTIONS: { value: TicketStatus | ''; label: string }[] = [
  { value: '', label: 'Todos los estados' },
  { value: 'Waiting', label: 'En espera' },
  { value: 'Called', label: 'Llamado' },
  { value: 'InProgress', label: 'En atención' },
  { value: 'Completed', label: 'Finalizado' },
  { value: 'Absent', label: 'Ausente' },
  { value: 'Cancelled', label: 'Anulado' },
];

@Component({
  selector: 'app-turnos',
  standalone: true,
  imports: [FormsModule, Icon, ConfirmDialog],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './turnos.html',
  styleUrl: './turnos.scss',
})
export class Turnos {
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);
  protected readonly access = inject(AccessService);
  protected readonly ctx = inject(ContextService);

  protected readonly fmtDateTime = fmtDateTime;
  protected readonly fmtTime = fmtTime;
  protected readonly ticketStatusLabel = ticketStatusLabel;
  protected readonly ticketStatusMark = ticketStatusMark;
  protected readonly journeyStatusLabel = journeyStatusLabel;
  protected readonly journeyStatusMark = journeyStatusMark;
  protected readonly priorityLabel = priorityLabel;
  protected readonly priorityClass = priorityClass;
  protected readonly idMethodLabel = identificationMethodLabel;
  protected readonly areaFor = areaKeyFromCode;
  protected readonly statusOptions = STATUS_OPTIONS;

  protected status: TicketStatus | '' = '';
  protected date = '';
  protected readonly page = signal(1);

  protected readonly loading = signal(false);
  protected readonly data = signal<PagedResult<Ticket> | null>(null);
  protected readonly selected = signal<Ticket | null>(null);

  protected readonly rows = computed(() => this.data()?.items ?? []);
  protected readonly totalPages = computed(() => this.data()?.totalPages ?? 1);

  constructor() {
    effect(() => {
      // Recarga cuando cambia la sede de contexto.
      this.ctx.clinicId();
      this.page();
      this.load();
    });
  }

  protected applyFilters(): void {
    this.page.set(1);
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.api
      .tickets({
        status: this.status || undefined,
        clinicId: this.ctx.clinicId() ?? undefined,
        date: this.date || undefined,
        page: this.page(),
        pageSize: 20,
      })
      .pipe(catchError(() => of(null)))
      .subscribe((res) => {
        this.loading.set(false);
        if (res) this.data.set(res);
      });
  }

  protected open(t: Ticket): void {
    this.selected.set(t);
    this.api
      .ticket(t.id)
      .pipe(catchError(() => of(t)))
      .subscribe((full) => this.selected.set(full));
  }
  protected close(): void {
    this.selected.set(null);
  }

  protected go(delta: number): void {
    const next = this.page() + delta;
    if (next >= 1 && next <= this.totalPages()) this.page.set(next);
  }

  protected confirmCancel(dialog: ConfirmDialog): void {
    if (this.selected()) dialog.open();
  }
  protected doCancel(): void {
    const t = this.selected();
    if (!t) return;
    this.api.cancelTicket(t.id).subscribe({
      next: (updated) => {
        this.toast.success(`Turno ${updated.ticketCode} anulado.`);
        this.selected.set(updated);
        this.load();
      },
      error: (err) => this.toast.error(describeHttpError(err, 'No fue posible anular el turno.')),
    });
  }
}
