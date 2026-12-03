import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-admin-login',
  standalone: false,
  templateUrl: './admin-login.component.html',
  styleUrl: './admin-login.component.css'
})
export class AdminLoginComponent {
  emailOrPhone = '';
  password = '';
  errorMessage = '';
  submitting = false;

  constructor(private auth: AuthService, private router: Router) {}

  submit(): void {
    this.errorMessage = '';
    this.submitting = true;
    this.auth.loginAdmin({ emailOrPhone: this.emailOrPhone, password: this.password }).subscribe({
      next: () => {
        this.submitting = false;
        this.router.navigate(['/admin/dashboard']);
      },
      error: (err) => {
        this.submitting = false;
        this.errorMessage = this.auth.extractErrorMessage(err, 'Admin login failed.');
      }
    });
  }
}