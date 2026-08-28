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
import { ServicePoint } from '../../../core/models/api';
import { servicePointStatusLabel, servicePointStatusMark } from '../../../shared/util/labels';

type Draft = { id: number | null; name: string; isActive: boolean };

@Component({
  selector: 'app-puestos',
  standalone: true,
  imports: [FormsModule, Icon, ConfirmDialog],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './puestos.html',
})
export class Puestos {
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);
  protected readonly ctx = inject(ContextService);
  protected readonly access = inject(AccessService);

  protected readonly statusLabel = servicePointStatusLabel;
  protected readonly statusMark = servicePointStatusMark;

  protected readonly loading = signal(false);
  protected readonly rows = signal<ServicePoint[]>([]);
  protected readonly editing = signal<Draft | null>(null);
  protected readonly saving = signal(false);
  private toDelete: ServicePoint | null = null;

  protected readonly hasDept = computed(() => this.ctx.departmentId() != null);

  constructor() {
    effect(() => {
      this.ctx.departmentId();
      this.load();
    });
  }

  protected load(): void {
    const deptId = this.ctx.departmentId();
    if (deptId == null) {
      this.rows.set([]);
      return;
    }
    this.loading.set(true);
    this.api
      .servicePoints(deptId)
      .pipe(catchError(() => of([] as ServicePoint[])))
      .subscribe((list) => {
        this.loading.set(false);
        this.rows.set(list);
      });
  }

  protected create(): void {
    this.editing.set({ id: null, name: '', isActive: true });
  }
  protected edit(p: ServicePoint): void {
    this.editing.set({ id: p.id, name: p.name, isActive: p.isActive });
  }
  protected cancel(): void {
    this.editing.set(null);
  }

  protected save(): void {
    const d = this.editing();
    const deptId = this.ctx.departmentId();
    if (!d || deptId == null || !d.name.trim()) {
      this.toast.error('El nombre es obligatorio.');
      return;
    }
    this.saving.set(true);
    const body = { departmentId: deptId, name: d.name.trim(), isActive: d.isActive };
    const req = d.id == null ? this.api.createServicePoint(body) : this.api.updateServicePoint(d.id, body);
    req.subscribe({
      next: () => {
        this.saving.set(false);
        this.toast.success(d.id == null ? 'Puesto creado.' : 'Puesto actualizado.');
        this.editing.set(null);
        this.load();
      },
      error: (err) => {
        this.saving.set(false);
        this.toast.error(describeHttpError(err, 'No fue posible guardar el puesto.'));
      },
    });
  }

  protected askDelete(p: ServicePoint, dialog: ConfirmDialog): void {
    this.toDelete = p;
    dialog.open();
  }
  protected doDelete(): void {
    const p = this.toDelete;
    if (!p) return;
    this.api.deleteServicePoint(p.id).subscribe({
      next: () => {
        this.toast.success('Puesto eliminado.');
        this.load();
      },
      error: (err) => this.toast.error(describeHttpError(err, 'No fue posible eliminar el puesto.')),
    });
  }
}
