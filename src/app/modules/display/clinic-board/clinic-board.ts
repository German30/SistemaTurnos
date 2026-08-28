import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  OnInit,
  computed,
  inject,
  input,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { ApiService } from '../../../core/services/api.service';
import { RealtimeService } from '../../../core/services/realtime.service';
import { ThemeService } from '../../../core/services/theme.service';
import { Icon } from '../../../shared/ui/icon';
import { ClinicSummary } from '../../../core/models/api';
import { fmtTime } from '../../../shared/util/format';
import { areaKey } from '../../../shared/util/labels';

@Component({
  selector: 'app-clinic-board',
  standalone: true,
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './clinic-board.html',
  styleUrl: './clinic-board.scss',
})
export class ClinicBoard implements OnInit {
  private readonly api = inject(ApiService);
  private readonly rt = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly theme = inject(ThemeService);
  protected readonly fmtTime = fmtTime;

  readonly clinicId = input.required<string>();
  protected readonly data = signal<ClinicSummary | null>(null);
  protected readonly connected = computed(() => this.rt.state() === 'live');

  protected areaFor(name: string, prefix: string): string {
    return areaKey(null, `${name} ${prefix}`);
  }

  ngOnInit(): void {
    const id = Number(this.clinicId());
    if (!Number.isFinite(id)) return;

    this.reload(id);
    void this.rt.watchClinic(id);
    this.destroyRef.onDestroy(() => void this.rt.unwatchClinic(id));

    const poll = setInterval(() => this.reload(id), 15_000);
    this.destroyRef.onDestroy(() => clearInterval(poll));

    this.rt.queueChanged$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((p) => {
      if (p.clinicId === id) this.reload(id);
    });
    this.rt.ticketEvent$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((e) => {
      if (e.clinicId === id) this.reload(id);
    });
  }

  private reload(id: number): void {
    this.api
      .clinicSummary(id)
      .pipe(catchError(() => of(this.data())))
      .subscribe((d) => {
        if (d) this.data.set(d);
      });
  }
}
