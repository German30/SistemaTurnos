import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  AuthResponse,
  LoginRequest,
  RegisterStaffRequest,
  StaffProfile,
} from '../models/api';

const TOKEN_KEY = 'turnos.token';
const USER_KEY = 'turnos.user';
const EXP_KEY = 'turnos.exp';

function read(key: string): string | null {
  try {
    return typeof localStorage === 'undefined' ? null : localStorage.getItem(key);
  } catch {
    return null;
  }
}
function write(key: string, value: string | null): void {
  try {
    if (typeof localStorage === 'undefined') return;
    if (value === null) localStorage.removeItem(key);
    else localStorage.setItem(key, value);
  } catch {
    /* sin almacenamiento — la sesión no sobrevive a una recarga */
  }
}
function parseUser(raw: string | null): StaffProfile | null {
  if (!raw) return null;
  try {
    return JSON.parse(raw) as StaffProfile;
  } catch {
    return null;
  }
}

/**
 * El backend responde al login con el perfil completo del usuario junto al
 * token y su expiración, así que no hace falta decodificar el JWT: se guarda el
 * trío y la identidad se lee de ahí. El backend sigue siendo la autoridad
 * (responde 401 cuando el token real caduca).
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);
  private readonly base = `${environment.apiUrl}/auth`;

  private readonly tokenSig = signal<string | null>(read(TOKEN_KEY));
  private readonly userSig = signal<StaffProfile | null>(parseUser(read(USER_KEY)));
  private readonly expSig = signal<number | null>(Number(read(EXP_KEY)) || null);

  readonly session = this.userSig.asReadonly();
  readonly role = computed<StaffRoleOrEmpty>(() => this.userSig()?.role ?? '');

  readonly isLoggedIn = computed(() => {
    if (!this.tokenSig() || !this.userSig()) return false;
    const exp = this.expSig();
    return exp == null || exp > Date.now();
  });

  login(body: LoginRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.base}/login`, body).pipe(
      tap((res) => this.persist(res)),
    );
  }

  /** Bootstrap: mientras `staff_users` esté vacía, crea el primer usuario (Admin)
   *  sin token. Después, restringido a administradores por el backend. */
  register(body: RegisterStaffRequest): Observable<StaffProfile> {
    return this.http.post<StaffProfile>(`${this.base}/register`, body);
  }

  refreshProfile(): Observable<StaffProfile> {
    return this.http.get<StaffProfile>(`${this.base}/me`).pipe(
      tap((user) => {
        this.userSig.set(user);
        write(USER_KEY, JSON.stringify(user));
      }),
    );
  }

  getToken(): string | null {
    return this.tokenSig();
  }

  private persist(res: AuthResponse): void {
    const exp = new Date(res.expiresAt).getTime();
    write(TOKEN_KEY, res.accessToken);
    write(USER_KEY, JSON.stringify(res.user));
    write(EXP_KEY, String(exp));
    this.tokenSig.set(res.accessToken);
    this.userSig.set(res.user);
    this.expSig.set(exp);
  }

  /** Cierre de sesión iniciado por el usuario: revoca el token en el backend
   *  (efecto inmediato) y limpia el estado local. */
  logoutUser(): void {
    const token = this.tokenSig();
    if (token) {
      this.http.post(`${this.base}/logout`, {}).subscribe({ error: () => {} });
    }
    this.logout();
  }

  logout(): void {
    write(TOKEN_KEY, null);
    write(USER_KEY, null);
    write(EXP_KEY, null);
    this.tokenSig.set(null);
    this.userSig.set(null);
    this.expSig.set(null);
  }

  logoutAndRedirect(returnUrl?: string): void {
    this.logout();
    this.router.navigate(['/acceso'], {
      queryParams: returnUrl && returnUrl !== '/' ? { returnUrl } : undefined,
    });
  }
}

type StaffRoleOrEmpty = StaffProfile['role'] | '';
