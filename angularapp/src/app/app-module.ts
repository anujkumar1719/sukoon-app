import { NgModule } from '@angular/core';
import { BrowserModule } from '@angular/platform-browser';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';

import { AppRoutingModule } from './app-routing-module';
import { App } from './app';
import { authInterceptor } from './core/interceptors/auth.interceptor';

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
import { AdminMembershipComponent } from './admin/admin-membership.component/admin-membership.component';
import { UserMembershipComponent } from './user/user-membership.component/user-membership.component';
import { UserBookingsComponent } from './user/user-bookings.component/user-bookings.component';
import { AdminBookingsComponent } from './admin/admin-bookings.component/admin-bookings.component';

@NgModule({
  declarations: [
    App,
    UserLoginComponent,
    UserRegisterComponent,
    VerifyOtpComponent,
    ForgotPasswordComponent,
    AdminLoginComponent,
    RegisterAdminComponent,
    UserDashboardComponent,
    AdminDashboardComponent,
    UserCatalogComponent,
    AdminCatalogComponent,
    AdminMembershipComponent,
    UserMembershipComponent,
    UserBookingsComponent,
    AdminBookingsComponent,
  ],
  imports: [BrowserModule, FormsModule, RouterModule, AppRoutingModule],
  providers: [provideHttpClient(withInterceptors([authInterceptor]))],
  bootstrap: [App],
})
export class AppModule {}
