import { Component } from '@angular/core';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-register-admin',
  standalone: false,
  templateUrl: './register-admin.component.html',
  styleUrl: './register-admin.component.css'
})
export class RegisterAdminComponent {
  email = '';
  phoneNumber = '';
  password = '';
  message = '';
  errorMessage = '';
  submitting = false;

  constructor(private auth: AuthService) {}

  submit(): void {
    this.message = '';
    this.errorMessage = '';
    this.submitting = true;
    this.auth
      .registerAdmin({
        email: this.email,
        phoneNumber: this.phoneNumber,
        password: this.password
      })
      .subscribe({
        next: (res) => {
          this.submitting = false;
          this.message = res?.message || 'New Admin profile registered successfully.';
          this.email = '';
          this.phoneNumber = '';
          this.password = '';
        },
        error: (err) => {
          this.submitting = false;
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to register admin.');
        }
      });
  }
}