import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { AccessService } from '../services/access.service';
import { ToastService } from '../services/toast.service';

/** Bloquea la consola y recuerda a dónde iba el usuario. */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (auth.isLoggedIn()) return true;
  auth.logout();
  return router.createUrlTree(['/acceso'], {
    queryParams: state.url && state.url !== '/' ? { returnUrl: state.url } : undefined,
  });
};

/** Mantiene fuera del acceso a quien ya tiene sesión. */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  return auth.isLoggedIn() ? router.createUrlTree(['/consola']) : true;
};

type Capability = 'frontDesk' | 'queue' | 'pharmacy' | 'reports' | 'patients' | 'catalogWrite';

/** Guard por capacidad. El backend ya responde 403; esto evita aterrizar en una
 *  pantalla que solo puede fallar y explica por qué. */
export function capGuard(cap: Capability): CanActivateFn {
  return () => {
    const access = inject(AccessService);
    const router = inject(Router);
    const toast = inject(ToastService);

    const allowed = {
      frontDesk: access.canFrontDesk(),
      queue: access.canQueue(),
      pharmacy: access.canPharmacy(),
      reports: access.canReports(),
      patients: access.canPatients(),
      catalogWrite: access.canCatalogWrite(),
    }[cap];

    if (allowed) return true;

    const reason = {
      frontDesk: 'El check-in y las citas son de Recepción o Administración.',
      queue: 'El panel de cola es del personal clínico y de Recepción.',
      pharmacy: 'La cola de farmacia es del rol Farmacia.',
      reports: 'Los reportes están reservados a Administración.',
      patients: 'El padrón de pacientes es de Recepción, Consultorio o Administración.',
      catalogWrite: 'Dar de alta o editar el catálogo está reservado a Administración.',
    }[cap];

    toast.info(`${reason} Tu rol es ${access.roleLabel()}.`);
    return router.createUrlTree(['/consola']);
  };
}
