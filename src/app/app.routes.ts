import { Routes } from '@angular/router';
import { authGuard, capGuard, guestGuard } from './core/guards/guards';

export const routes: Routes = [
  {
    path: 'acceso',
    canActivate: [guestGuard],
    title: 'Acceso · SistemaTurnos',
    loadComponent: () => import('./modules/auth/login/login').then((m) => m.Login),
  },

  /* ------------------------------------------------ consola del personal -- */
  {
    path: 'consola',
    canActivate: [authGuard],
    loadComponent: () => import('./modules/console/shell/shell').then((m) => m.Shell),
    children: [
      {
        path: 'tablero',
        title: 'Tablero de sede · SistemaTurnos',
        loadComponent: () =>
          import('./modules/console/tablero/tablero').then((m) => m.Tablero),
      },
      {
        path: 'cola',
        canActivate: [capGuard('queue')],
        title: 'Panel de cola · SistemaTurnos',
        loadComponent: () => import('./modules/console/cola/cola').then((m) => m.Cola),
      },
      {
        path: 'recepcion',
        canActivate: [capGuard('frontDesk')],
        title: 'Check-in · SistemaTurnos',
        loadComponent: () =>
          import('./modules/console/recepcion/recepcion').then((m) => m.Recepcion),
      },
      {
        path: 'farmacia',
        canActivate: [capGuard('pharmacy')],
        title: 'Farmacia · SistemaTurnos',
        loadComponent: () =>
          import('./modules/console/farmacia/farmacia').then((m) => m.Farmacia),
      },
      {
        path: 'turnos',
        title: 'Turnos · SistemaTurnos',
        loadComponent: () => import('./modules/console/turnos/turnos').then((m) => m.Turnos),
      },
      {
        path: 'catalogo',
        loadComponent: () =>
          import('./modules/console/catalogo/catalogo').then((m) => m.Catalogo),
        children: [
          {
            path: 'pacientes',
            title: 'Pacientes · SistemaTurnos',
            loadComponent: () =>
              import('./modules/console/catalogo/pacientes').then((m) => m.Pacientes),
          },
          {
            path: 'citas',
            canActivate: [capGuard('frontDesk')],
            title: 'Citas · SistemaTurnos',
            loadComponent: () =>
              import('./modules/console/catalogo/citas').then((m) => m.Citas),
          },
          {
            path: 'sedes',
            title: 'Sedes · SistemaTurnos',
            loadComponent: () =>
              import('./modules/console/catalogo/sedes').then((m) => m.Sedes),
          },
          {
            path: 'areas',
            title: 'Áreas · SistemaTurnos',
            loadComponent: () =>
              import('./modules/console/catalogo/areas').then((m) => m.Areas),
          },
          {
            path: 'puestos',
            title: 'Puestos · SistemaTurnos',
            loadComponent: () =>
              import('./modules/console/catalogo/puestos').then((m) => m.Puestos),
          },
          { path: '', redirectTo: 'pacientes', pathMatch: 'full' },
        ],
      },
      {
        path: 'reportes',
        canActivate: [capGuard('reports')],
        title: 'Reportes · SistemaTurnos',
        loadComponent: () =>
          import('./modules/console/reportes/reportes').then((m) => m.Reportes),
      },
      { path: '', redirectTo: 'tablero', pathMatch: 'full' },
    ],
  },

  /* ------------------------------------------- pantallas públicas (RF-04) -- */
  {
    path: 'sala/:departmentId',
    title: 'Sala de espera · SistemaTurnos',
    loadComponent: () =>
      import('./modules/display/waiting-room/waiting-room').then((m) => m.WaitingRoom),
  },
  {
    path: 'sede/:clinicId',
    title: 'Tablero de sede · SistemaTurnos',
    loadComponent: () =>
      import('./modules/display/clinic-board/clinic-board').then((m) => m.ClinicBoard),
  },

  /* --------------------------------------- seguimiento del paciente (QR) -- */
  {
    path: 't/:code',
    title: 'Seguí tu turno · SistemaTurnos',
    loadComponent: () => import('./modules/track/track').then((m) => m.Track),
  },

  { path: '', redirectTo: 'consola/tablero', pathMatch: 'full' },
  {
    path: '**',
    title: 'Ruta no encontrada · SistemaTurnos',
    loadComponent: () => import('./modules/not-found/not-found').then((m) => m.NotFound),
  },
];
