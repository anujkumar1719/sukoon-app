import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-verify-otp',
  standalone: false,
  templateUrl: './verify-otp.component.html',
  styleUrl: './verify-otp.component.css'
})
export class VerifyOtpComponent implements OnInit {
  emailOrPhone = '';
  otp = '';
  message = '';
  errorMessage = '';
  submitting = false;

  constructor(
    private auth: AuthService,
    private route: ActivatedRoute,
    private router: Router
  ) {}

  ngOnInit(): void {
    this.emailOrPhone = this.route.snapshot.queryParamMap.get('identifier') || '';
  }

  verify(): void {
    this.message = '';
    this.errorMessage = '';
    this.submitting = true;
    this.auth.verifyOtp({ emailOrPhone: this.emailOrPhone, otp: this.otp }).subscribe({
      next: (res) => {
        this.submitting = false;
        this.message = res?.message || 'Account verified successfully.';
        this.router.navigate(['/user/dashboard']);
      },
      error: (err) => {
        this.submitting = false;
        this.errorMessage = this.auth.extractErrorMessage(err, 'OTP verification failed.');
      }
    });
  }
}