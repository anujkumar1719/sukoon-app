import { ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import {
  AvailableSlotDto,
  BookingResponseDto,
  BookingService,
  PriceQuoteResponseDto
} from '../../core/services/booking.service';
import {
  MassageCatalogService,
  MassageRateDto,
  MassageTypeDto
} from '../../core/services/massage-catalog.service';

@Component({
  selector: 'app-user-bookings',
  standalone: false,
  templateUrl: './user-bookings.component.html',
  styleUrl: './user-bookings.component.css'
})
export class UserBookingsComponent implements OnInit {
  massageTypes: MassageTypeDto[] = [];
  selectedMassageName = '';
  selectedDate = this.getTodayDateString();
  selectedDurationMinutes: number | null = null;
  guestCount = 1;
  selectedSlotStartUtc = '';
  paymentMethod = 'UPI';
  notes = '';

  slots: AvailableSlotDto[] = [];
  quote: PriceQuoteResponseDto | null = null;
  myBookings: BookingResponseDto[] = [];

  loadingSlots = false;
  loadingQuote = false;
  submittingBooking = false;
  loadingBookings = false;
  cancellingId: number | null = null;

  message = '';
  errorMessage = '';

  constructor(
    private bookingService: BookingService,
    private catalogService: MassageCatalogService,
    private auth: AuthService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.loadMassagesAndInit();
    this.loadMyBookings();
  }

  get selectedMassage(): MassageTypeDto | undefined {
    return this.massageTypes.find((m) => m.name === this.selectedMassageName);
  }

  get activeRatesForSelectedMassage(): MassageRateDto[] {
    return this.selectedMassage?.rates?.filter((r) => r.isActive) || [];
  }

  backToDashboard(): void {
    this.router.navigate(['/user/dashboard']);
  }

  loadMassagesAndInit(): void {
    this.catalogService.getTypes(undefined, false).subscribe({
      next: (types) => {
        this.massageTypes = types || [];
        if (this.massageTypes.length > 0) {
          this.selectedMassageName = this.massageTypes[0].name;
          const rates = this.massageTypes[0].rates?.filter((r) => r.isActive) || [];
          this.selectedDurationMinutes = rates.length > 0 ? rates[0].durationMinutes : null;
          this.refreshSlotsAndQuote();
        }
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to load massage types.');
        this.cdr.detectChanges();
      }
    });
  }

  onMassageChange(): void {
    this.selectedSlotStartUtc = '';
    const rates = this.activeRatesForSelectedMassage;
    this.selectedDurationMinutes = rates.length > 0 ? rates[0].durationMinutes : null;
    this.refreshSlotsAndQuote();
  }

  onDurationOrDateChange(): void {
    this.selectedSlotStartUtc = '';
    this.refreshSlotsAndQuote();
  }

  onGuestCountChange(): void {
    const count = Number(this.guestCount);
    if (!Number.isFinite(count) || count < 1) {
      this.guestCount = 1;
    } else if (count > 20) {
      this.guestCount = 20;
    } else {
      this.guestCount = Math.floor(count);
    }
    this.loadQuote();
  }

  refreshSlotsAndQuote(): void {
    this.loadSlots();
    this.loadQuote();
  }

  loadSlots(): void {
    if (!this.selectedMassageName || !this.selectedDate) return;

    this.loadingSlots = true;
    this.errorMessage = '';
    this.bookingService
      .getAvailableSlots(this.selectedMassageName, this.selectedDate, this.selectedDurationMinutes)
      .pipe(
        finalize(() => {
          this.loadingSlots = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (res) => {
          this.slots = res?.data?.availableSlots || [];
          if (!this.slots.some((s) => s.startUtc === this.selectedSlotStartUtc)) {
            this.selectedSlotStartUtc = this.slots.length > 0 ? this.slots[0].startUtc : '';
          }
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.slots = [];
          this.selectedSlotStartUtc = '';
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to load available slots.');
          this.cdr.detectChanges();
        }
      });
  }

  loadQuote(): void {
    if (!this.selectedMassageName || !this.selectedDurationMinutes) {
      this.quote = null;
      return;
    }

    this.loadingQuote = true;
    this.bookingService
      .getPriceQuote({
        massageName: this.selectedMassageName,
        durationMinutes: Number(this.selectedDurationMinutes),
        guestCount: Number(this.guestCount) || 1
      })
      .pipe(
        finalize(() => {
          this.loadingQuote = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (q) => {
          this.quote = q;
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.quote = null;
          this.errorMessage = this.auth.extractErrorMessage(err, 'Unable to calculate price quote.');
          this.cdr.detectChanges();
        }
      });
  }

  selectSlot(slot: AvailableSlotDto): void {
    this.selectedSlotStartUtc = slot.startUtc;
  }

  createBooking(): void {
    this.message = '';
    this.errorMessage = '';

    if (!this.selectedMassageName || !this.selectedDurationMinutes || !this.selectedSlotStartUtc) {
      this.errorMessage = 'Please select a massage type, duration, and available time slot.';
      return;
    }

    this.submittingBooking = true;
    this.bookingService
      .createBooking({
        massageName: this.selectedMassageName,
        durationMinutes: Number(this.selectedDurationMinutes),
        guestCount: Number(this.guestCount) || 1,
        appointmentStartUtc: this.selectedSlotStartUtc,
        paymentMethod: this.paymentMethod,
        notes: this.notes.trim() || null
      })
      .pipe(
        finalize(() => {
          this.submittingBooking = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (res) => {
          this.message = res?.message || 'Booking processed successfully.';
          this.notes = '';
          this.selectedSlotStartUtc = '';
          this.refreshSlotsAndQuote();
          this.loadMyBookings();
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to create booking.');
          this.cdr.detectChanges();
        }
      });
  }

  loadMyBookings(): void {
    this.loadingBookings = true;
    this.bookingService
      .getMyBookings()
      .pipe(
        finalize(() => {
          this.loadingBookings = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (list) => {
          this.myBookings = list || [];
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to load your bookings.');
          this.cdr.detectChanges();
        }
      });
  }

  cancelBooking(bookingId: number): void {
    this.message = '';
    this.errorMessage = '';
    this.cancellingId = bookingId;

    this.bookingService
      .cancelMyBooking(bookingId)
      .pipe(
        finalize(() => {
          this.cancellingId = null;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (res) => {
          this.message = res?.message || 'Booking cancelled.';
          this.refreshSlotsAndQuote();
          this.loadMyBookings();
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Unable to cancel booking.');
          this.cdr.detectChanges();
        }
      });
  }

  private getTodayDateString(): string {
    return new Date().toISOString().slice(0, 10);
  }
}