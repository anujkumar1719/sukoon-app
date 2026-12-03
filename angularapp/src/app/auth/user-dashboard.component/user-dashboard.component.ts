import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-user-dashboard',
  standalone: false,
  templateUrl: './user-dashboard.component.html',
  styleUrl: './user-dashboard.component.css'
})
export class UserDashboardComponent {
  constructor(
    public auth: AuthService,
    private router: Router
  ) {}

  openCatalog(): void {
    this.router.navigate(['/user/catalog']);
  }

  openMemberships(): void {
    this.router.navigate(['/user/memberships']);
  }

  logout(): void {
    this.auth.logoutUser();
    this.router.navigate(['/login']);
  }
  openBookings(): void {
    this.router.navigate(['/user/bookings']);
  }
}