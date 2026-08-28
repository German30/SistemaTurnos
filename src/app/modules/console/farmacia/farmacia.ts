import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { ApiService } from '../../../core/services/api.service';
import { ContextService } from '../../../core/services/context.service';
import { RealtimeService } from '../../../core/services/realtime.service';
import { ToastService } from '../../../core/services/toast.service';
import { describeHttpError } from '../../../core/interceptors/error-interceptor';
import { Icon } from '../../../shared/ui/icon';
import { PharmacyQueueItem } from '../../../core/models/api';
import { fmtWait } from '../../../shared/util/format';
import { pharmacyStageLabel, priorityClass, priorityLabel } from '../../../shared/util/labels';

@Component({
  selector: 'app-farmacia',
  standalone: true,
  imports: [RouterLink, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './farmacia.html',
  styleUrl: './farmacia.scss',
})
export class Farmacia {
  private readonly api = inject(ApiService);
  private readonly rt = inject(RealtimeService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly ctx = inject(ContextService);

  protected readonly fmtWait = fmtWait;
  protected readonly stageLabel = pharmacyStageLabel;
  protected readonly priorityLabel = priorityLabel;
  protected readonly priorityClass = priorityClass;

  protected readonly loading = signal(false);
  protected readonly internal = signal<PharmacyQueueItem[]>([]);
  protected readonly publicQueue = signal<PharmacyQueueItem[]>([]);

  protected readonly preparing = computed(() =>
    this.internal().filter((i) => i.stage === 'Preparing' || i.stage === 'None'),
  );
  protected readonly ready = computed(() => this.internal().filter((i) => i.stage === 'Ready'));

  constructor() {
    let watched: number | null = null;
    effect(() => {
      const dept = this.ctx.departmentId();
      if (watched !== null && watched !== dept) void this.rt.unwatchDepartment(watched);
      if (dept != null) {
        watched = dept;
        void this.rt.watchDepartment(dept);
        this.reload(dept);
      } else {
        this.internal.set([]);
        this.publicQueue.set([]);
      }
    });
    this.destroyRef.onDestroy(() => {
      if (watched != null) void this.rt.unwatchDepartment(watched);
    });

    this.rt.queueChanged$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((p) => {
      if (p.departmentId === this.ctx.departmentId()) this.reload(p.departmentId, true);
    });
    this.rt.ticketEvent$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((e) => {
      if (e.departmentId === this.ctx.departmentId()) this.reload(e.departmentId, true);
    });
  }

  protected reload(deptId = this.ctx.departmentId(), quiet = false): void {
    if (deptId == null) return;
    if (!quiet) this.loading.set(true);
    forkJoin({
      internal: this.api.pharmacyInternal(deptId).pipe(catchError(() => of([] as PharmacyQueueItem[]))),
      publicQueue: this.api
        .pharmacyPublic(deptId)
        .pipe(catchError(() => of([] as PharmacyQueueItem[]))),
    }).subscribe(({ internal, publicQueue }) => {
      this.loading.set(false);
      this.internal.set(internal);
      this.publicQueue.set(publicQueue);
    });
  }

  protected markPreparing(i: PharmacyQueueItem): void {
    this.run(this.api.pharmacyPreparing(i.journeyId), `${i.displayCode} en preparación.`);
  }
  protected markReady(i: PharmacyQueueItem): void {
    this.run(this.api.pharmacyReady(i.journeyId), `${i.displayCode} lista para retirar.`);
  }
  protected markDelivered(i: PharmacyQueueItem): void {
    this.run(this.api.pharmacyDeliver(i.journeyId), `${i.displayCode} entregada.`);
  }

  private run(obs: Observable<unknown>, ok: string): void {
    obs.subscribe({
      next: () => {
        this.toast.success(ok);
        this.reload(this.ctx.departmentId() ?? undefined, true);
      },
      error: (err) => this.toast.error(describeHttpError(err, 'La operación no pudo completarse.')),
    });
  }
}
