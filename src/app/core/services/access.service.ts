import { Injectable, computed, inject } from '@angular/core';
import { AuthService } from './auth.service';
import { StaffRole } from '../models/api';

/**
 * Espejo en el cliente de los `[Authorize(Roles = ...)]` del backend
 * (`Common/Roles.cs`). NO es seguridad: la API sigue siendo la autoridad y
 * responde 403. Sirve para no ofrecer acciones que el rol tiene prohibidas —
 * un botón que solo puede fallar es peor que un botón ausente.
 *
 *   FrontDesk      = Admin, Reception
 *   ClinicalStaff  = Doctor, Laboratory, Pharmacy
 *   Cola (queue)   = ClinicalStaff + Reception   (Admin NO opera la cola)
 *   Farmacia       = Pharmacy
 *   Reportes       = Admin
 *   Catálogo       = lectura cualquiera; escritura Admin
 */
@Injectable({ providedIn: 'root' })
export class AccessService {
  private readonly auth = inject(AuthService);

  readonly role = computed<StaffRole | ''>(() => this.auth.session()?.role ?? '');
  readonly clinicId = computed(() => this.auth.session()?.clinicId ?? null);

  readonly isAdmin = computed(() => this.role() === 'Admin');
  readonly isReception = computed(() => this.role() === 'Reception');
  readonly isPharmacy = computed(() => this.role() === 'Pharmacy');

  private has(...roles: StaffRole[]): boolean {
    const r = this.role();
    return r !== '' && roles.includes(r);
  }

  readonly canFrontDesk = computed(() => this.has('Admin', 'Reception'));
  readonly canQueue = computed(() => this.has('Doctor', 'Laboratory', 'Pharmacy', 'Reception'));
  readonly canPharmacy = computed(() => this.has('Pharmacy'));
  readonly canReports = computed(() => this.has('Admin'));
  readonly canPatients = computed(() => this.has('Admin', 'Reception', 'Doctor'));
  readonly canCatalogWrite = computed(() => this.has('Admin'));
  readonly canAnyStaff = computed(() => this.role() !== '');

  /** Etiqueta corta del alcance, para explicarle al usuario qué está viendo. */
  readonly roleLabel = computed(() => roleLabel(this.role()));
  readonly scopeLabel = computed(() => (this.isAdmin() ? 'Acceso total' : this.roleLabel()));
}

export function roleLabel(role: StaffRole | ''): string {
  switch (role) {
    case 'Admin':
      return 'Administración';
    case 'Reception':
      return 'Recepción';
    case 'Doctor':
      return 'Consultorio';
    case 'Laboratory':
      return 'Laboratorio';
    case 'Pharmacy':
      return 'Farmacia';
    default:
      return 'Sin rol';
  }
}
