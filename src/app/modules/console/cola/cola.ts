import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  effect,
  inject,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Observable, forkJoin, of } from 'rxjs';
import { catchError, map } from 'rxjs/operators';
import { ApiService } from '../../../core/services/api.service';
import { AuthService } from '../../../core/services/auth.service';
import { ContextService } from '../../../core/services/context.service';
import { RealtimeService } from '../../../core/services/realtime.service';
import { ToastService } from '../../../core/services/toast.service';
import { describeHttpError } from '../../../core/interceptors/error-interceptor';
import { Icon } from '../../../shared/ui/icon';
import { Department, QueueEntry, ServicePoint, Ticket, TicketJourney } from '../../../core/models/api';
import { fmtWait } from '../../../shared/util/format';
import {
  areaKey,
  areaKeyFromCode,
  journeyStatusLabel,
  priorityClass,
  priorityLabel,
  servicePointStatusLabel,
  servicePointStatusMark,
} from '../../../shared/util/labels';

@Component({
  selector: 'app-cola',
  standalone: true,
  imports: [FormsModule, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './cola.html',
  styleUrl: './cola.scss',
})
export class Cola {
  private readonly api = inject(ApiService);
  private readonly auth = inject(AuthService);
  private readonly rt = inject(RealtimeService);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly ctx = inject(ContextService);

  protected readonly fmtWait = fmtWait;
  protected readonly journeyStatusLabel = journeyStatusLabel;
  protected readonly priorityLabel = priorityLabel;
  protected readonly priorityClass = priorityClass;
  protected readonly spStatusLabel = servicePointStatusLabel;
  protected readonly spStatusMark = servicePointStatusMark;
  protected readonly areaFor = areaKeyFromCode;

  protected readonly loading = signal(false);
  protected readonly queue = signal<QueueEntry[]>([]);
  protected readonly points = signal<ServicePoint[]>([]);
  protected readonly serving = signal<TicketJourney[]>([]);
  protected readonly calling = signal(false);
  protected readonly justCalled = signal<number | null>(null);

  protected readonly deriveOpen = signal(false);
  private readonly deriveJourney = signal<number | null>(null);
  protected readonly deriveTargets = signal<number[]>([]);
  protected deriveNotes = '';

  /** journey.id → ticket.id, para poder derivar (la API deriva por ticketId). */
  private readonly journeyToTicket = new Map<number, number>();

  protected readonly area = computed(() =>
    areaKey(this.ctx.department()?.kind, this.ctx.department()?.name ?? ''),
  );
  protected readonly point = computed(
    () => this.points().find((p) => p.id === this.ctx.servicePointId()) ?? null,
  );
  protected readonly canCall = computed(() => {
    const p = this.point();
    return !!p && p.status === 'Open' && this.queue().length > 0 && !this.calling();
  });
  protected readonly otherDepartments = computed<Department[]>(() =>
    this.ctx.clinicDepartments().filter((d) => d.id !== this.ctx.departmentId()),
  );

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
        this.queue.set([]);
        this.points.set([]);
        this.serving.set([]);
      }
    });
    this.destroyRef.onDestroy(() => {
      if (watched != null) void this.rt.unwatchDepartment(watched);
    });

    this.rt.queueChanged$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((p) => {
      if (p.departmentId === this.ctx.departmentId()) this.softReload();
    });
    this.rt.ticketEvent$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((e) => {
      if (e.departmentId === this.ctx.departmentId()) this.softReload();
    });
  }

  protected reload(deptId = this.ctx.departmentId()): void {
    if (deptId == null) return;
    this.loading.set(true);
    forkJoin({
      points: this.api.servicePoints(deptId).pipe(catchError(() => of([] as ServicePoint[]))),
      queue: this.api.queue(deptId).pipe(catchError(() => of([] as QueueEntry[]))),
      serving: this.loadServing(deptId),
    }).subscribe(({ points, queue, serving }) => {
      this.loading.set(false);
      this.points.set(points);
      this.queue.set(queue);
      this.serving.set(serving);
      if (this.ctx.servicePointId() == null) {
        const open = points.find((p) => p.status === 'Open') ?? points[0];
        if (open) this.ctx.setServicePoint(open.id);
      }
    });
  }

  private softReload(): void {
    const deptId = this.ctx.departmentId();
    if (deptId == null) return;
    this.api
      .queue(deptId)
      .pipe(catchError(() => of(this.queue())))
      .subscribe((q) => this.queue.set(q));
    this.loadServing(deptId).subscribe((s) => this.serving.set(s));
  }

  private loadServing(deptId: number): Observable<TicketJourney[]> {
    return forkJoin({
      called: this.api
        .tickets({ departmentId: deptId, status: 'Called', pageSize: 50 })
        .pipe(catchError(() => of(null))),
      inProgress: this.api
        .tickets({ departmentId: deptId, status: 'InProgress', pageSize: 50 })
        .pipe(catchError(() => of(null))),
    }).pipe(
      map(({ called, inProgress }) =>
        this.pick([...(called?.items ?? []), ...(inProgress?.items ?? [])], deptId),
      ),
    );
  }

  // La transformación va aparte para poder mapear journey→ticket.
  private pick(tickets: Ticket[], deptId: number): TicketJourney[] {
    this.journeyToTicket.clear();
    const out: TicketJourney[] = [];
    for (const t of tickets) {
      for (const j of t.journey) this.journeyToTicket.set(j.id, t.id);
      const j = t.journey.find(
        (x) => x.departmentId === deptId && (x.status === 'Called' || x.status === 'InProgress'),
      );
      if (j) out.push(j);
    }
    return out.sort((a, b) => (a.calledAt ?? '').localeCompare(b.calledAt ?? ''));
  }

  /* --------------------------------------------------------- acciones -- */

  protected setPoint(value: string): void {
    this.ctx.setServicePoint(value ? Number(value) : null);
  }

  protected openPoint(): void {
    const p = this.point();
    const uid = this.auth.session()?.id;
    if (!p || uid == null) return;
    this.run(this.api.openServicePoint(p.id, uid), 'Puesto abierto.');
  }
  protected pausePoint(): void {
    const p = this.point();
    if (p) this.run(this.api.pauseServicePoint(p.id), 'Puesto en pausa.');
  }
  protected closePoint(): void {
    const p = this.point();
    if (p) this.run(this.api.closeServicePoint(p.id), 'Puesto cerrado.');
  }

  protected callNext(): void {
    const deptId = this.ctx.departmentId();
    const spId = this.ctx.servicePointId();
    if (deptId == null || spId == null) return;
    this.calling.set(true);
    this.api.callNext(deptId, spId).subscribe({
      next: (j) => {
        this.calling.set(false);
        this.toast.success(`Turno ${j.displayCode} llamado.`);
        this.justCalled.set(j.id);
        setTimeout(() => this.justCalled.set(null), 800);
        this.softReload();
      },
      error: (err) => {
        this.calling.set(false);
        this.toast.error(describeHttpError(err, 'No fue posible llamar el siguiente turno.'));
      },
    });
  }

  protected recall(j: TicketJourney): void {
    this.run(this.api.recall(j.id), `Turno ${j.displayCode} re-llamado.`);
  }
  protected start(j: TicketJourney): void {
    this.run(this.api.startJourney(j.id), `Atención de ${j.displayCode} iniciada.`);
  }
  protected complete(j: TicketJourney): void {
    this.run(this.api.completeJourney(j.id), `Etapa de ${j.displayCode} finalizada.`);
  }
  protected absent(j: TicketJourney): void {
    this.run(this.api.absentJourney(j.id), `${j.displayCode} marcado como ausente.`);
  }

  protected openDerive(j: TicketJourney): void {
    this.deriveJourney.set(j.id);
    this.deriveTargets.set([]);
    this.deriveNotes = '';
    this.deriveOpen.set(true);
  }
  protected toggleTarget(id: number): void {
    this.deriveTargets.update((cur) =>
      cur.includes(id) ? cur.filter((x) => x !== id) : [...cur, id],
    );
  }
  protected confirmDerive(): void {
    const jid = this.deriveJourney();
    const ticketId = jid != null ? this.journeyToTicket.get(jid) : null;
    const targets = this.deriveTargets();
    if (ticketId == null || targets.length === 0) return;
    this.api
      .derive(ticketId, {
        targetDepartmentIds: targets,
        notes: this.deriveNotes.trim() || null,
        priorityBump: null,
      })
      .subscribe({
        next: () => {
          this.deriveOpen.set(false);
          this.toast.success('Turno derivado a otra área.');
          this.softReload();
        },
        error: (err) => this.toast.error(describeHttpError(err, 'No fue posible derivar el turno.')),
      });
  }

  private run(obs: Observable<unknown>, ok: string): void {
    obs.subscribe({
      next: () => {
        this.toast.success(ok);
        this.softReload();
      },
      error: (err) => this.toast.error(describeHttpError(err, 'La operación no pudo completarse.')),
    });
  }
}
