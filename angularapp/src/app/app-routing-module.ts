import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { userGuard, adminGuard } from './core/guards/role.guards';

import { UserLoginComponent } from './auth/user-login.component/user-login.component';
import { UserRegisterComponent } from './auth/user-register.component/user-register.component';
import { VerifyOtpComponent } from './auth/verify-otp.component/verify-otp.component';
import { ForgotPasswordComponent } from './auth/forgot-password.component/forgot-password.component';
import { AdminLoginComponent } from './auth/admin-login.component/admin-login.component';
import { RegisterAdminComponent } from './auth/register-admin.component/register-admin.component';
import { UserDashboardComponent } from './auth/user-dashboard.component/user-dashboard.component';
import { AdminDashboardComponent } from './auth/admin-dashboard.component/admin-dashboard.component';
import { UserCatalogComponent } from './user/user-catalog.component/user-catalog.component';
import { AdminCatalogComponent } from './admin/admin-catalog.component/admin-catalog.component';
import { UserMembershipComponent } from './user/user-membership.component/user-membership.component';
import { AdminMembershipComponent } from './admin/admin-membership.component/admin-membership.component';
import { UserBookingsComponent } from './user/user-bookings.component/user-bookings.component';
import { AdminBookingsComponent } from './admin/admin-bookings.component/admin-bookings.component';

const routes: Routes = [
  { path: '', redirectTo: 'login', pathMatch: 'full' },

  // User Auth Routes
  { path: 'login', component: UserLoginComponent },
  { path: 'register', component: UserRegisterComponent },
  { path: 'verify-otp', component: VerifyOtpComponent },
  { path: 'forgot-password', component: ForgotPasswordComponent },

  // Protected User Workspace
  { path: 'user/dashboard', component: UserDashboardComponent, canActivate: [userGuard] },
  { path: 'user/catalog', component: UserCatalogComponent, canActivate: [userGuard] },
  { path: 'user/memberships', component: UserMembershipComponent, canActivate: [userGuard] },

  // Dedicated Admin Portal Routes (separate tab entry)
  { path: 'admin/login', component: AdminLoginComponent },
  { path: 'admin/forgot-password', component: ForgotPasswordComponent },
  { path: 'admin/dashboard', component: AdminDashboardComponent, canActivate: [adminGuard] },
  { path: 'admin/catalog', component: AdminCatalogComponent, canActivate: [adminGuard] },
  { path: 'admin/memberships', component: AdminMembershipComponent, canActivate: [adminGuard] },
  { path: 'admin/register-admin', component: RegisterAdminComponent, canActivate: [adminGuard] },
  { path: 'admin/bookings', component: AdminBookingsComponent, canActivate: [adminGuard] },
  { path: 'user/bookings', component: UserBookingsComponent, canActivate: [userGuard] },
  { path: '**', redirectTo: 'login' }
];

@NgModule({
  imports: [RouterModule.forRoot(routes)],
  exports: [RouterModule]
})
export class AppRoutingModule {}