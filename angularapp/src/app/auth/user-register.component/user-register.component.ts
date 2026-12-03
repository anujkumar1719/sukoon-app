import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-user-register',
  standalone: false,
  templateUrl: './user-register.component.html',
  styleUrl: './user-register.component.css'
})
export class UserRegisterComponent {
  email = '';
  phoneNumber = '';
  password = '';
  message = '';
  errorMessage = '';
  submitting = false;

  constructor(private auth: AuthService, private router: Router) {}

  submit(): void {
    this.message = '';
    this.errorMessage = '';
    this.submitting = true;
    this.auth
      .registerUser({
        email: this.email,
        phoneNumber: this.phoneNumber,
        password: this.password
      })
      .subscribe({
        next: (res) => {
          this.submitting = false;
          this.message = res?.message || 'Registration initiated.';
          this.router.navigate(['/verify-otp'], { queryParams: { identifier: this.email } });
        },
        error: (err) => {
          this.submitting = false;
          this.errorMessage = this.auth.extractErrorMessage(err, 'Registration failed.');
        }
      });
  }
}