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
import { of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { ApiService } from '../../../core/services/api.service';
import { ContextService } from '../../../core/services/context.service';
import { RealtimeService } from '../../../core/services/realtime.service';
import { Icon } from '../../../shared/ui/icon';
import { ClinicSummary } from '../../../core/models/api';
import { fmtTime } from '../../../shared/util/format';
import { areaKey } from '../../../shared/util/labels';

@Component({
  selector: 'app-tablero',
  standalone: true,
  imports: [RouterLink, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './tablero.html',
  styleUrl: './tablero.scss',
})
export class Tablero {
  private readonly api = inject(ApiService);
  private readonly rt = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly ctx = inject(ContextService);
  protected readonly fmtTime = fmtTime;

  protected readonly loading = signal(false);
  protected readonly summary = signal<ClinicSummary | null>(null);

  protected readonly totalWaiting = computed(() =>
    (this.summary()?.departments ?? []).reduce((n, d) => n + d.waiting, 0),
  );
  protected readonly totalInProgress = computed(() =>
    (this.summary()?.departments ?? []).reduce((n, d) => n + d.inProgress, 0),
  );

  protected areaFor(name: string, prefix: string): string {
    return areaKey(null, `${name} ${prefix}`);
  }

  constructor() {
    let watched: number | null = null;
    effect(() => {
      const clinicId = this.ctx.clinicId();
      if (watched !== null && watched !== clinicId) void this.rt.unwatchClinic(watched);
      if (clinicId != null) {
        watched = clinicId;
        void this.rt.watchClinic(clinicId);
        this.reload(clinicId);
      } else {
        this.summary.set(null);
      }
    });
    this.destroyRef.onDestroy(() => {
      if (watched != null) void this.rt.unwatchClinic(watched);
    });

    this.rt.queueChanged$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((p) => {
      if (p.clinicId === this.ctx.clinicId()) this.reload(p.clinicId, true);
    });
    this.rt.ticketEvent$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((e) => {
      if (e.clinicId === this.ctx.clinicId()) this.reload(e.clinicId, true);
    });
  }

  protected reload(clinicId = this.ctx.clinicId(), quiet = false): void {
    if (clinicId == null) return;
    if (!quiet) this.loading.set(true);
    this.api
      .clinicSummary(clinicId)
      .pipe(catchError(() => of(null)))
      .subscribe((s) => {
        this.loading.set(false);
        if (s) this.summary.set(s);
      });
  }
}
