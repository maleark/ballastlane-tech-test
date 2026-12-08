import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { StatusResponse } from '../../models/auth.model';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);

  readonly isRegisterMode = signal(false);
  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);
  readonly publicStatus = signal<StatusResponse | null>(null);

  readonly form = this.fb.nonNullable.group({
    username: [''],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(6)]],
  });

  fillDemo(): void {
    this.isRegisterMode.set(false);
    this.errorMessage.set(null);
    this.form.patchValue({
      email: 'admin@demo.com',
      password: 'Demo123!',
    });
  }

  toggleMode(): void {
    this.isRegisterMode.update((v) => !v);
    this.errorMessage.set(null);
  }

  checkPublicEndpoint(): void {
    this.authService.getPublicStatus().subscribe({
      next: (res) => this.publicStatus.set(res),
      error: () => this.errorMessage.set('Could not reach Auth.Api on http://localhost:5001.'),
    });
  }

  onSubmit(): void {
    this.errorMessage.set(null);
    const { username, email, password } = this.form.getRawValue();

    if (this.isRegisterMode() && username.trim().length < 3) {
      this.errorMessage.set('Username must be at least 3 characters.');
      return;
    }
    if (this.form.controls.email.invalid || this.form.controls.password.invalid) {
      this.errorMessage.set('Please enter a valid email and a password of at least 6 characters.');
      return;
    }

    this.loading.set(true);
    const request$ = this.isRegisterMode()
      ? this.authService.register({ username: username.trim(), email, password })
      : this.authService.login({ email, password });

    request$.subscribe({
      next: () => {
        this.loading.set(false);
        this.router.navigate(['/inventory']);
      },
      error: (err) => {
        this.loading.set(false);
        this.errorMessage.set(err?.error?.error ?? 'Authentication failed. Check API status.');
      },
    });
  }
}
