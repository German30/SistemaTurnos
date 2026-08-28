import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { ApiService } from '../../../core/services/api.service';
import { AccessService } from '../../../core/services/access.service';
import { ToastService } from '../../../core/services/toast.service';
import { describeHttpError } from '../../../core/interceptors/error-interceptor';
import { Icon } from '../../../shared/ui/icon';
import { ConfirmDialog } from '../../../shared/ui/confirm-dialog';
import { Clinic } from '../../../core/models/api';

type Draft = { id: number | null; name: string; address: string };

@Component({
  selector: 'app-sedes',
  standalone: true,
  imports: [FormsModule, Icon, ConfirmDialog],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './sedes.html',
})
export class Sedes {
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);
  protected readonly access = inject(AccessService);

  protected readonly loading = signal(false);
  protected readonly rows = signal<Clinic[]>([]);
  protected readonly editing = signal<Draft | null>(null);
  protected readonly saving = signal(false);
  private toDelete: Clinic | null = null;

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.api
      .clinics()
      .pipe(catchError(() => of([] as Clinic[])))
      .subscribe((list) => {
        this.loading.set(false);
        this.rows.set(list);
      });
  }

  protected create(): void {
    this.editing.set({ id: null, name: '', address: '' });
  }
  protected edit(c: Clinic): void {
    this.editing.set({ id: c.id, name: c.name, address: c.address ?? '' });
  }
  protected cancel(): void {
    this.editing.set(null);
  }

  protected save(): void {
    const d = this.editing();
    if (!d || !d.name.trim()) {
      this.toast.error('El nombre es obligatorio.');
      return;
    }
    this.saving.set(true);
    const body = { name: d.name.trim(), address: d.address.trim() || null };
    const req = d.id == null ? this.api.createClinic(body) : this.api.updateClinic(d.id, body);
    req.subscribe({
      next: () => {
        this.saving.set(false);
        this.toast.success(d.id == null ? 'Sede creada.' : 'Sede actualizada.');
        this.editing.set(null);
        this.load();
      },
      error: (err) => {
        this.saving.set(false);
        this.toast.error(describeHttpError(err, 'No fue posible guardar la sede.'));
      },
    });
  }

  protected askDelete(c: Clinic, dialog: ConfirmDialog): void {
    this.toDelete = c;
    dialog.open();
  }
  protected doDelete(): void {
    const c = this.toDelete;
    if (!c) return;
    this.api.deleteClinic(c.id).subscribe({
      next: () => {
        this.toast.success('Sede eliminada.');
        this.load();
      },
      error: (err) => this.toast.error(describeHttpError(err, 'No fue posible eliminar la sede.')),
    });
  }
}
