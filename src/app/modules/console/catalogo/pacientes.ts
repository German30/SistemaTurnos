import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Subject, debounceTime, distinctUntilChanged, of, switchMap } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ApiService } from '../../../core/services/api.service';
import { ToastService } from '../../../core/services/toast.service';
import { describeHttpError } from '../../../core/interceptors/error-interceptor';
import { Icon } from '../../../shared/ui/icon';
import { PagedResult, Patient, PatientRequest } from '../../../core/models/api';

type Draft = PatientRequest & { id: number | null };

const EMPTY: Draft = {
  id: null,
  documentId: '',
  firstName: '',
  lastName: '',
  phone: '',
  email: '',
  isPriority: false,
};

@Component({
  selector: 'app-pacientes',
  standalone: true,
  imports: [FormsModule, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './pacientes.html',
})
export class Pacientes {
  private readonly api = inject(ApiService);
  private readonly toast = inject(ToastService);

  protected query = '';
  private readonly query$ = new Subject<string>();
  protected readonly page = signal(1);
  protected readonly loading = signal(false);
  protected readonly data = signal<PagedResult<Patient> | null>(null);

  protected readonly editing = signal<Draft | null>(null);
  protected readonly saving = signal(false);

  protected readonly rows = computed(() => this.data()?.items ?? []);
  protected readonly totalPages = computed(() => this.data()?.totalPages ?? 1);

  constructor() {
    this.query$
      .pipe(
        debounceTime(280),
        distinctUntilChanged(),
        switchMap((q) => {
          this.loading.set(true);
          this.page.set(1);
          return this.api.patients(q, 1, 20).pipe(catchError(() => of(null)));
        }),
        takeUntilDestroyed(),
      )
      .subscribe((res) => {
        this.loading.set(false);
        if (res) this.data.set(res);
      });
    this.load();
  }

  protected onSearch(): void {
    this.query$.next(this.query.trim());
  }

  protected load(): void {
    this.loading.set(true);
    this.api
      .patients(this.query.trim(), this.page(), 20)
      .pipe(catchError(() => of(null)))
      .subscribe((res) => {
        this.loading.set(false);
        if (res) this.data.set(res);
      });
  }

  protected go(delta: number): void {
    const next = this.page() + delta;
    if (next >= 1 && next <= this.totalPages()) {
      this.page.set(next);
      this.load();
    }
  }

  protected create(): void {
    this.editing.set({ ...EMPTY });
  }
  protected edit(p: Patient): void {
    this.editing.set({
      id: p.id,
      documentId: p.documentId,
      firstName: p.firstName,
      lastName: p.lastName,
      phone: p.phone ?? '',
      email: p.email ?? '',
      isPriority: p.isPriority,
    });
  }
  protected cancel(): void {
    this.editing.set(null);
  }

  protected save(): void {
    const d = this.editing();
    if (!d || this.saving()) return;
    if (!d.documentId.trim() || !d.firstName.trim() || !d.lastName.trim()) {
      this.toast.error('Documento, nombre y apellido son obligatorios.');
      return;
    }
    this.saving.set(true);
    const body: PatientRequest = {
      documentId: d.documentId.trim(),
      firstName: d.firstName.trim(),
      lastName: d.lastName.trim(),
      phone: d.phone?.trim() || null,
      email: d.email?.trim() || null,
      isPriority: d.isPriority,
    };
    const req = d.id == null ? this.api.createPatient(body) : this.api.updatePatient(d.id, body);
    req.subscribe({
      next: () => {
        this.saving.set(false);
        this.toast.success(d.id == null ? 'Paciente dado de alta.' : 'Paciente actualizado.');
        this.editing.set(null);
        this.load();
      },
      error: (err) => {
        this.saving.set(false);
        this.toast.error(describeHttpError(err, 'No fue posible guardar el paciente.'));
      },
    });
  }
}
