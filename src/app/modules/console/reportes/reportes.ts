import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { ApiService } from '../../../core/services/api.service';
import { ContextService } from '../../../core/services/context.service';
import { Icon } from '../../../shared/ui/icon';
import { NoShowRow, ServiceTimeRow, WaitingTimeRow } from '../../../core/models/api';
import { fmtMinutes, fmtPercent } from '../../../shared/util/format';

@Component({
  selector: 'app-reportes',
  standalone: true,
  imports: [FormsModule, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './reportes.html',
  styleUrl: './reportes.scss',
})
export class Reportes {
  private readonly api = inject(ApiService);
  protected readonly ctx = inject(ContextService);
  protected readonly fmtMinutes = fmtMinutes;
  protected readonly fmtPercent = fmtPercent;

  protected from = '';
  protected to = '';
  protected departmentId: number | null = null;

  protected readonly loading = signal(false);
  protected readonly waiting = signal<WaitingTimeRow[]>([]);
  protected readonly service = signal<ServiceTimeRow[]>([]);
  protected readonly noShow = signal<NoShowRow[]>([]);

  protected readonly maxWait = computed(() =>
    Math.max(1, ...this.waiting().map((r) => r.avgWaitMinutes)),
  );
  protected readonly departments = computed(() => this.ctx.clinicDepartments());

  constructor() {
    this.run();
  }

  protected run(): void {
    this.loading.set(true);
    const filter = {
      from: this.from || undefined,
      to: this.to || undefined,
      clinicId: this.ctx.clinicId() ?? undefined,
      departmentId: this.departmentId ?? undefined,
    };
    forkJoin({
      w: this.api.waitingTimes(filter).pipe(catchError(() => of(null))),
      s: this.api.serviceTimes(filter).pipe(catchError(() => of(null))),
      n: this.api.noShow(filter).pipe(catchError(() => of(null))),
    }).subscribe(({ w, s, n }) => {
      this.loading.set(false);
      this.waiting.set(w?.rows ?? []);
      this.service.set(s?.rows ?? []);
      this.noShow.set(n?.rows ?? []);
    });
  }

  protected barScale(v: number): string {
    return `scaleX(${(v / this.maxWait()).toFixed(4)})`;
  }
}
