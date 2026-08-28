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
import { of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { ApiService } from '../../core/services/api.service';
import { ThemeService } from '../../core/services/theme.service';
import { Icon } from '../../shared/ui/icon';
import { TicketTracking } from '../../core/models/api';
import { fmtWait } from '../../shared/util/format';
import {
  areaKeyFromCode,
  journeyStatusLabel,
  ticketStatusLabel,
  ticketStatusMark,
} from '../../shared/util/labels';

@Component({
  selector: 'app-track',
  standalone: true,
  imports: [Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './track.html',
  styleUrl: './track.scss',
})
export class Track implements OnInit {
  private readonly api = inject(ApiService);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly theme = inject(ThemeService);

  protected readonly fmtWait = fmtWait;
  protected readonly ticketStatusLabel = ticketStatusLabel;
  protected readonly ticketStatusMark = ticketStatusMark;
  protected readonly journeyStatusLabel = journeyStatusLabel;

  readonly code = input.required<string>();

  protected readonly data = signal<TicketTracking | null>(null);
  protected readonly error = signal(false);
  protected readonly updatedAt = signal<Date | null>(null);

  protected readonly area = computed(() =>
    areaKeyFromCode(this.data()?.currentDisplayCode ?? ''),
  );
  protected readonly isDone = computed(() => {
    const s = this.data()?.status;
    return s === 'Completed' || s === 'Cancelled';
  });

  ngOnInit(): void {
    this.reload();
    const poll = setInterval(() => this.reload(), 15_000);
    this.destroyRef.onDestroy(() => clearInterval(poll));
  }

  protected reload(): void {
    this.api
      .track(this.code())
      .pipe(catchError(() => of(null)))
      .subscribe((d) => {
        if (d) {
          this.data.set(d);
          this.error.set(false);
          this.updatedAt.set(new Date());
        } else if (!this.data()) {
          this.error.set(true);
        }
      });
  }
}
