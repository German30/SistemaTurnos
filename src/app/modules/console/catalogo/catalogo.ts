import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AccessService } from '../../../core/services/access.service';
import { Icon } from '../../../shared/ui/icon';

interface Tab {
  path: string;
  label: string;
  icon: string;
  visible: () => boolean;
}

@Component({
  selector: 'app-catalogo',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, RouterOutlet, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="pagina">
      <div class="pagina-head">
        <div>
          <h1>Catálogo</h1>
          <p class="lede">Padrón de pacientes, citas y la estructura de sedes, áreas y puestos.</p>
        </div>
      </div>

      <nav class="cat-tabs" aria-label="Secciones del catálogo">
        @for (t of tabs(); track t.path) {
          <a
            class="cat-tab"
            [routerLink]="t.path"
            routerLinkActive="activo"
            #rla="routerLinkActive"
            [attr.aria-current]="rla.isActive ? 'page' : null"
          >
            <app-icon [name]="t.icon" [size]="16" />
            {{ t.label }}
          </a>
        }
      </nav>

      <router-outlet />
    </div>
  `,
  styles: [
    `
      .cat-tabs {
        display: flex;
        gap: 4px;
        flex-wrap: wrap;
        padding: 4px;
        background: var(--bg-inset);
        border: 1px solid var(--line);
        border-radius: var(--r-md);
      }
      .cat-tab {
        display: inline-flex;
        align-items: center;
        gap: 7px;
        padding: 9px 13px;
        border-radius: var(--r-sm);
        font-size: var(--fs-sm);
        font-weight: 700;
        color: var(--text-muted);
        transition: background-color var(--dur) var(--ease), color var(--dur) var(--ease);
      }
      .cat-tab:hover {
        color: var(--text);
      }
      .cat-tab.activo {
        background: var(--bg-surface);
        color: var(--accent);
        box-shadow: var(--shadow-sm);
      }
    `,
  ],
})
export class Catalogo {
  private readonly access = inject(AccessService);

  private readonly all: Tab[] = [
    { path: 'pacientes', label: 'Pacientes', icon: 'users', visible: () => this.access.canPatients() },
    { path: 'citas', label: 'Citas', icon: 'calendar', visible: () => this.access.canFrontDesk() },
    { path: 'sedes', label: 'Sedes', icon: 'building', visible: () => true },
    { path: 'areas', label: 'Áreas', icon: 'door', visible: () => true },
    { path: 'puestos', label: 'Puestos', icon: 'monitor', visible: () => true },
  ];
  protected readonly tabs = computed(() => this.all.filter((t) => t.visible()));
}
