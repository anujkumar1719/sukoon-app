import { ChangeDetectorRef, Component } from '@angular/core';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-forgot-password',
  standalone: false,
  templateUrl: './forgot-password.component.html',
  styleUrl: './forgot-password.component.css'
})
export class ForgotPasswordComponent {
  emailOrPhone = '';
  otp = '';
  newPassword = '';
  confirmPassword = '';
  otpSent = false;
  sendingOtp = false;
  resetting = false;
  message = '';
  errorMessage = '';

  constructor(
    private auth: AuthService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {}

  get isAdminRoute(): boolean {
    return this.router.url.startsWith('/admin');
  }

  get loginPath(): string {
    return this.isAdminRoute ? '/admin/login' : '/login';
  }

  requestOtp(): void {
    this.message = '';
    this.errorMessage = '';
    this.sendingOtp = true;
    this.auth
      .forgotPassword({ emailOrPhone: this.emailOrPhone })
      .pipe(
        finalize(() => {
          this.sendingOtp = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (res) => {
          this.otpSent = true;
          this.message = res?.message || 'Password reset OTP sent.';
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Unable to send OTP.');
          this.cdr.detectChanges();
        }
      });
  }

  resetPassword(): void {
    this.message = '';
    this.errorMessage = '';
    if (this.newPassword !== this.confirmPassword) {
      this.errorMessage = 'New password and confirm password do not match.';
      return;
    }

    this.resetting = true;
    this.auth
      .resetPassword({
        emailOrPhone: this.emailOrPhone,
        otp: this.otp,
        newPassword: this.newPassword
      })
      .pipe(
        finalize(() => {
          this.resetting = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (res) => {
          this.message = res?.message || 'Password reset successful.';
          this.cdr.detectChanges();
          setTimeout(() => this.router.navigate([this.loginPath]), 1000);
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Password reset failed.');
          this.cdr.detectChanges();
        }
      });
  }
}