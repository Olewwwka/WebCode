import { Component, signal, ViewEncapsulation } from '@angular/core';
import { FormBuilder, FormGroup, Validators, ReactiveFormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CommonModule } from '@angular/common';
import { TuiAlertService } from '@taiga-ui/core';
import { AuthService } from '../../services/auth.service';
import { LoginRequest } from '../../models/login.request';
import { FallingLettersComponent } from '../falling-letters/falling-letters.component';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    RouterLink,
    FallingLettersComponent
  ],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
})
export class LoginComponent {
  loginForm: FormGroup;
  isLoading = signal(false);

  constructor(
    private fb: FormBuilder,
    private authService: AuthService,
    private router: Router,
    private alerts: TuiAlertService
  ) {
    this.loginForm = this.fb.group({
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(6)]]
    });
  }

  onSubmit(): void {
    if (this.loginForm.invalid) {
      Object.values(this.loginForm.controls).forEach(control => {
        if (control.invalid) {
          control.markAsDirty();
          control.updateValueAndValidity({ onlySelf: true });
        }
      });
      return;
    }
  
    this.isLoading.set(true);
    const credentials: LoginRequest = this.loginForm.value;
  
    this.authService.login(credentials).subscribe({
      next: () => {
        this.alerts.open('Успешный вход!', { label: 'Успех' }).subscribe();
        this.router.navigate(['/home']);
      },
      error: (error: any) => {
        this.alerts.open(
          error.error?.message || 'Ошибка входа. Проверьте данные.',
          { label: 'Ошибка' }
        ).subscribe();
        this.isLoading.set(false);
      }
    });
  }

  get email() {
    return this.loginForm.get('email');
  }

  get password() {
    return this.loginForm.get('password');
  }
}