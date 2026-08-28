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
import { AnnouncerService } from '../../../core/services/announcer.service';
import { ThemeService } from '../../../core/services/theme.service';
import { Icon } from '../../../shared/ui/icon';
import { WaitingRoom as WaitingRoomDto } from '../../../core/models/api';
import { fmtTime } from '../../../shared/util/format';
import { areaKey, areaKeyFromCode } from '../../../shared/util/labels';

const ANNOUNCE_TYPES = new Set([
  'TicketCalled',
  'TicketRecalled',
  'PharmacyReady',
  'TicketDerived',
]);

@Component({
  selector: 'app-waiting-room',
  standalone: true,
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './waiting-room.html',
  styleUrl: './waiting-room.scss',
})
export class WaitingRoom implements OnInit {
  private readonly api = inject(ApiService);
  private readonly rt = inject(RealtimeService);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly announcer = inject(AnnouncerService);
  protected readonly theme = inject(ThemeService);
  protected readonly fmtTime = fmtTime;
  protected readonly areaForCode = areaKeyFromCode;

  readonly departmentId = input.required<string>();

  protected readonly data = signal<WaitingRoomDto | null>(null);
  protected readonly flash = signal<string | null>(null);
  protected readonly connected = computed(() => this.rt.state() === 'live');

  protected readonly area = computed(() =>
    areaKey(null, this.data()?.departmentName ?? ''),
  );

  ngOnInit(): void {
    const id = Number(this.departmentId());
    if (!Number.isFinite(id)) return;

    this.reload(id);
    void this.rt.watchDepartment(id);
    this.destroyRef.onDestroy(() => void this.rt.unwatchDepartment(id));

    // Refresco de respaldo por si el canal cae.
    const poll = setInterval(() => this.reload(id), 20_000);
    this.destroyRef.onDestroy(() => clearInterval(poll));

    this.rt.queueChanged$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((p) => {
      if (p.departmentId === id) this.reload(id);
    });
    this.rt.ticketEvent$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((e) => {
      if (e.departmentId !== id) return;
      this.reload(id);
      if (ANNOUNCE_TYPES.has(e.type)) {
        this.flash.set(e.displayCode);
        setTimeout(() => this.flash.set(null), 6000);
        this.announcer.announce(e.ttsText, e.voice, e.volume);
      }
    });
  }

  private reload(id: number): void {
    this.api
      .waitingRoom(id)
      .pipe(catchError(() => of(this.data())))
      .subscribe((d) => {
        if (d) this.data.set(d);
      });
  }
}
