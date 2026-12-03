import { ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import { BookingResponseDto, BookingService } from '../../core/services/booking.service';

@Component({
  selector: 'app-admin-bookings',
  standalone: false,
  templateUrl: './admin-bookings.component.html',
  styleUrl: './admin-bookings.component.css'
})
export class AdminBookingsComponent implements OnInit {
  bookings: BookingResponseDto[] = [];
  statusFilter = '';
  massageSearch = '';
  selectedStatusByBooking: Record<number, string> = {};

  readonly allowedStatuses = ['AwaitingPayment', 'Pending', 'Confirmed', 'Completed', 'Cancelled'];

  loading = false;
  updatingId: number | null = null;
  message = '';
  errorMessage = '';

  constructor(
    private bookingService: BookingService,
    private auth: AuthService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.loadBookings();
  }

  backToDashboard(): void {
    this.router.navigate(['/admin/dashboard']);
  }

  loadBookings(): void {
    this.loading = true;
    this.errorMessage = '';

    this.bookingService
      .getAllBookings(this.statusFilter, this.massageSearch)
      .pipe(
        finalize(() => {
          this.loading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (list) => {
          this.bookings = list || [];
          for (const b of this.bookings) {
            this.selectedStatusByBooking[b.bookingId] = b.status;
          }
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to load bookings.');
          this.cdr.detectChanges();
        }
      });
  }

  updateStatus(booking: BookingResponseDto): void {
    this.message = '';
    this.errorMessage = '';
    const nextStatus = this.selectedStatusByBooking[booking.bookingId] || booking.status;
    this.updatingId = booking.bookingId;

    this.bookingService
      .updateBookingStatus(booking.bookingId, nextStatus)
      .pipe(
        finalize(() => {
          this.updatingId = null;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (updated) => {
          this.message = `Booking #${updated.bookingId} status updated to ${updated.status}.`;
          this.loadBookings();
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to update booking status.');
          this.cdr.detectChanges();
        }
      });
  }
}