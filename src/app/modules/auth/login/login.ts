import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../../core/services/auth.service';
import { ThemeService } from '../../../core/services/theme.service';
import { describeHttpError } from '../../../core/interceptors/error-interceptor';
import { Icon } from '../../../shared/ui/icon';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [FormsModule, Icon],
  changeDetection: ChangeDetectionStrategy.OnPush,
  templateUrl: './login.html',
  styleUrl: './login.scss',
})
export class Login {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  protected readonly theme = inject(ThemeService);

  protected readonly mode = signal<'login' | 'bootstrap'>('login');
  protected readonly form = { fullName: '', email: '', password: '' };
  protected readonly error = signal('');
  protected readonly loading = signal(false);
  protected readonly showPass = signal(false);
  protected readonly year = new Date().getFullYear();

  protected toggleMode(): void {
    this.mode.set(this.mode() === 'login' ? 'bootstrap' : 'login');
    this.error.set('');
  }

  protected submit(ngForm: NgForm): void {
    if (this.loading()) return;
    if (ngForm.invalid) {
      ngForm.control.markAllAsTouched();
      this.error.set('Completá los campos para continuar.');
      return;
    }
    this.loading.set(true);
    this.error.set('');

    const email = this.form.email.trim().toLowerCase();
    const password = this.form.password;

    if (this.mode() === 'bootstrap') {
      this.auth
        .register({
          fullName: this.form.fullName.trim(),
          email,
          password,
          role: 'Admin',
          clinicId: null,
        })
        .subscribe({
          next: () => this.doLogin(email, password),
          error: (err) => this.fail(err, 'No fue posible crear el administrador inicial.'),
        });
      return;
    }
    this.doLogin(email, password);
  }

  private doLogin(email: string, password: string): void {
    this.auth.login({ email, password }).subscribe({
      next: () => {
        this.loading.set(false);
        const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
        this.router.navigateByUrl(this.safeReturn(returnUrl));
      },
      error: (err) =>
        this.fail(
          err,
          err?.status === 400
            ? 'Correo o contraseña incorrectos. Verificá tus datos.'
            : 'No fue posible iniciar sesión.',
        ),
    });
  }

  private fail(err: unknown, fallback: string): void {
    this.loading.set(false);
    this.error.set(describeHttpError(err, fallback));
  }

  private safeReturn(candidate: string | null): string {
    if (!candidate) return '/consola';
    return candidate.startsWith('/') && !candidate.startsWith('//') ? candidate : '/consola';
  }
}
