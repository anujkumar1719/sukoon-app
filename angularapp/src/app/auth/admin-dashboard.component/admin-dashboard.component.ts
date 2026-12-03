import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-admin-dashboard',
  standalone: false,
  templateUrl: './admin-dashboard.component.html',
  styleUrl: './admin-dashboard.component.css'
})
export class AdminDashboardComponent {
  constructor(
    public auth: AuthService,
    private router: Router
  ) {}

  openCatalog(): void {
    this.router.navigate(['/admin/catalog']);
  }

  openMemberships(): void {
    this.router.navigate(['/admin/memberships']);
  }

  openRegisterAdmin(): void {
    this.router.navigate(['/admin/register-admin']);
  }
  openBookings(): void {
    this.router.navigate(['/admin/bookings']);
  }

  logout(): void {
    this.auth.logoutAdmin();
    this.router.navigate(['/admin/login']);
  }
}