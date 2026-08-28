import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  HostListener,
  computed,
  inject,
  signal,
} from '@angular/core';
import {
  NavigationEnd,
  Router,
  RouterLink,
  RouterLinkActive,
  RouterOutlet,
} from '@angular/router';
import { filter } from 'rxjs';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AuthService } from '../../../core/services/auth.service';
import { AccessService } from '../../../core/services/access.service';
import { ThemeService } from '../../../core/services/theme.service';
import { ContextService } from '../../../core/services/context.service';
import { Icon } from '../../../shared/ui/icon';
import { ConfirmDialog } from '../../../shared/ui/confirm-dialog';
import { capFirst, initials } from '../../../shared/util/format';
import { areaKey } from '../../../shared/util/labels';

interface NavItem {
  path: string;
  label: string;
  icon: string;
  visible: () => boolean;
}

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, RouterLink, RouterLinkActive, Icon, ConfirmDialog],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './shell.html',
  styleUrl: './shell.scss',
})
export class Shell {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly access = inject(AccessService);
  protected readonly theme = inject(ThemeService);
  protected readonly ctx = inject(ContextService);

  protected readonly session = this.auth.session;
  protected readonly initials = computed(() => initials(this.session()?.fullName ?? 'Usuario'));

  protected readonly railOpen = signal(false);
  protected readonly menuOpen = signal(false);

  private readonly navAll: NavItem[] = [
    { path: '/consola/tablero', label: 'Tablero', icon: 'board', visible: () => true },
    { path: '/consola/cola', label: 'Cola', icon: 'queue', visible: () => this.access.canQueue() },
    {
      path: '/consola/recepcion',
      label: 'Check-in',
      icon: 'checkin',
      visible: () => this.access.canFrontDesk(),
    },
    {
      path: '/consola/farmacia',
      label: 'Farmacia',
      icon: 'pharmacy',
      visible: () => this.access.canPharmacy(),
    },
    { path: '/consola/turnos', label: 'Turnos', icon: 'tickets', visible: () => true },
    { path: '/consola/catalogo', label: 'Catálogo', icon: 'catalog', visible: () => true },
    {
      path: '/consola/reportes',
      label: 'Reportes',
      icon: 'reports',
      visible: () => this.access.canReports(),
    },
  ];
  protected readonly nav = computed(() => this.navAll.filter((i) => i.visible()));

  protected readonly areaAttr = computed(() =>
    areaKey(this.ctx.department()?.kind, this.ctx.department()?.name ?? ''),
  );

  private readonly tick = signal(new Date());
  protected readonly clock = computed(() =>
    capFirst(
      new Intl.DateTimeFormat('es-AR', {
        weekday: 'short',
        day: '2-digit',
        month: 'short',
        hour: '2-digit',
        minute: '2-digit',
      }).format(this.tick()),
    ),
  );

  constructor() {
    this.ctx.load();

    const destroyRef = inject(DestroyRef);
    const timer = setInterval(() => this.tick.set(new Date()), 30_000);
    destroyRef.onDestroy(() => clearInterval(timer));

    this.router.events
      .pipe(
        filter((e) => e instanceof NavigationEnd),
        takeUntilDestroyed(destroyRef),
      )
      .subscribe(() => {
        this.railOpen.set(false);
        this.menuOpen.set(false);
      });
  }

  @HostListener('document:keydown.escape')
  protected onEscape(): void {
    this.railOpen.set(false);
    this.menuOpen.set(false);
  }

  /** Cierra el menú de cuenta al clickear fuera de él (sin un scrim que tape el
   *  propio menú y se coma los clics de sus items). */
  @HostListener('document:click', ['$event.target'])
  protected onDocumentClick(target: EventTarget | null): void {
    if (this.menuOpen() && target instanceof HTMLElement && !target.closest('.cuenta')) {
      this.menuOpen.set(false);
    }
  }

  protected onClinicChange(value: string): void {
    this.ctx.setClinic(value ? Number(value) : null);
  }
  protected onDepartmentChange(value: string): void {
    this.ctx.setDepartment(value ? Number(value) : null);
  }

  protected confirmLogout(dialog: ConfirmDialog): void {
    this.menuOpen.set(false);
    dialog.open();
  }
  protected doLogout(): void {
    this.auth.logoutUser();
    this.router.navigate(['/acceso']);
  }
}
