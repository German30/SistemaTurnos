import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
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
import { Department, DepartmentKind } from '../../../core/models/api';
import { areaKey, departmentKindLabel } from '../../../shared/util/labels';

type Draft = {
  id: number | null;
  name: string;
  codePrefix: string;
  kind: DepartmentKind;
  defaultServiceMinutes: number;
};

const KINDS: DepartmentKind[] = ['Reception', 'Medical', 'Laboratory', 'Pharmacy', 'Other'];

@Component({
  selector: 'app-areas',
  standalone: true,
  imports: [FormsModule, Icon, ConfirmDialog],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './areas.html',
})
export class Areas {
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);
  protected readonly ctx = inject(ContextService);
  protected readonly access = inject(AccessService);

  protected readonly kinds = KINDS;
  protected readonly kindLabel = departmentKindLabel;
  protected readonly areaFor = areaKey;

  protected readonly loading = signal(false);
  protected readonly rows = signal<Department[]>([]);
  protected readonly editing = signal<Draft | null>(null);
  protected readonly saving = signal(false);
  private toDelete: Department | null = null;

  protected readonly hasClinic = computed(() => this.ctx.clinicId() != null);

  constructor() {
    this.load();
  }

  protected load(): void {
    const clinicId = this.ctx.clinicId();
    if (clinicId == null) {
      this.rows.set([]);
      return;
    }
    this.loading.set(true);
    this.api
      .departments(clinicId)
      .pipe(catchError(() => of([] as Department[])))
      .subscribe((list) => {
        this.loading.set(false);
        this.rows.set(list);
      });
  }

  protected create(): void {
    this.editing.set({
      id: null,
      name: '',
      codePrefix: '',
      kind: 'Medical',
      defaultServiceMinutes: 10,
    });
  }
  protected edit(d: Department): void {
    this.editing.set({
      id: d.id,
      name: d.name,
      codePrefix: d.codePrefix,
      kind: d.kind,
      defaultServiceMinutes: d.defaultServiceMinutes,
    });
  }
  protected cancel(): void {
    this.editing.set(null);
  }

  protected save(): void {
    const d = this.editing();
    const clinicId = this.ctx.clinicId();
    if (!d || clinicId == null) return;
    if (!d.name.trim() || !d.codePrefix.trim()) {
      this.toast.error('Nombre y prefijo son obligatorios.');
      return;
    }
    this.saving.set(true);
    const body = {
      clinicId,
      name: d.name.trim(),
      codePrefix: d.codePrefix.trim().toUpperCase(),
      kind: d.kind,
      defaultServiceMinutes: Number(d.defaultServiceMinutes) || 10,
    };
    const req = d.id == null ? this.api.createDepartment(body) : this.api.updateDepartment(d.id, body);
    req.subscribe({
      next: () => {
        this.saving.set(false);
        this.toast.success(d.id == null ? 'Área creada.' : 'Área actualizada.');
        this.editing.set(null);
        this.load();
      },
      error: (err) => {
        this.saving.set(false);
        this.toast.error(describeHttpError(err, 'No fue posible guardar el área.'));
      },
    });
  }

  protected askDelete(d: Department, dialog: ConfirmDialog): void {
    this.toDelete = d;
    dialog.open();
  }
  protected doDelete(): void {
    const d = this.toDelete;
    if (!d) return;
    this.api.deleteDepartment(d.id).subscribe({
      next: () => {
        this.toast.success('Área eliminada.');
        this.load();
      },
      error: (err) => this.toast.error(describeHttpError(err, 'No fue posible eliminar el área.')),
    });
  }
}
