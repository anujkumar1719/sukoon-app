import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-user-login',
  standalone: false,
  templateUrl: './user-login.component.html',
  styleUrl: './user-login.component.css'
})
export class UserLoginComponent {
  emailOrPhone = '';
  password = '';
  errorMessage = '';
  submitting = false;

  constructor(private auth: AuthService, private router: Router) {}

  submit(): void {
    this.errorMessage = '';
    this.submitting = true;
    this.auth.loginUser({ emailOrPhone: this.emailOrPhone, password: this.password }).subscribe({
      next: () => {
        this.submitting = false;
        this.router.navigate(['/user/dashboard']);
      },
      error: (err) => {
        this.submitting = false;
        this.errorMessage = this.auth.extractErrorMessage(err, 'Login failed.');
      }
    });
  }
}