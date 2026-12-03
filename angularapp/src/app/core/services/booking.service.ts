import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface AvailableSlotDto {
  startUtc: string;
  endUtc: string;
  timeLabelUtc: string;
  durationMinutes: number;
}

export interface AvailableSlotsResponseDto {
  massageName: string;
  date: string;
  durationMinutes: number;
  unitPrice: number;
  availableSlots: AvailableSlotDto[];
}

export interface AvailableSlotsApiResponse {
  message: string;
  data: AvailableSlotsResponseDto;
}

export interface PriceQuoteRequest {
  massageName?: string | null;
  massageRateId?: number | null;
  durationMinutes?: number | null;
  guestCount: number;
}

export interface PriceQuoteResponseDto {
  massageName: string;
  durationMinutes: number;
  guestCount: number;
  unitPrice: number;
  standardTotalPrice: number;
  hasActiveMembership: boolean;
  membershipPlanName?: string | null;
  freeGuestCount: number;
  paidGuestCount: number;
  membershipSlotsToUse: number;
  membershipMinutesToUse: number;
  remainingSlotsAfterBooking: number;
  remainingMinutesAfterBooking: number;
  payableTotalPrice: number;
  isCompletelyFree: boolean;
  requiresPayment: boolean;
  pricingSummary: string;
}

export interface CreateBookingRequest {
  massageName?: string | null;
  massageRateId?: number | null;
  durationMinutes?: number | null;
  guestCount: number;
  appointmentStartUtc: string;
  paymentMethod: string;
  notes?: string | null;
}

export interface BookingResponseDto {
  bookingId: number;
  userId: number;
  customerEmail: string;
  customerPhone: string;
  massageTypeId: number;
  massageName: string;
  massageRateId: number;
  durationMinutes: number;
  guestCount: number;
  freeGuestCount: number;
  paidGuestCount: number;
  membershipSlotsUsed: number;
  membershipMinutesUsed: number;
  unitPrice: number;
  totalPrice: number;
  isCompletelyFree: boolean;
  status: string;
  paymentStatus: string;
  paymentId?: number | null;
  paymentOrderReference?: string | null;
  appointmentStartUtc: string;
  appointmentEndUtc: string;
  notes?: string | null;
  createdAtUtc: string;
}

export interface CreateBookingApiResponse {
  message: string;
  data: BookingResponseDto;
}

@Injectable({ providedIn: 'root' })
export class BookingService {
  private readonly baseUrl = `${environment.apiUrl}/Bookings`;

  constructor(private http: HttpClient) {}

  getAvailableSlots(
    massageName: string,
    date: string,
    durationMinutes?: number | null
  ): Observable<AvailableSlotsApiResponse> {
    let params = new HttpParams()
      .set('massageName', massageName)
      .set('date', date);

    if (durationMinutes !== undefined && durationMinutes !== null) {
      params = params.set('durationMinutes', String(durationMinutes));
    }

    return this.http.get<AvailableSlotsApiResponse>(`${this.baseUrl}/available-slots`, { params });
  }

  getPriceQuote(payload: PriceQuoteRequest): Observable<PriceQuoteResponseDto> {
    return this.http.post<PriceQuoteResponseDto>(`${this.baseUrl}/quote`, payload);
  }

  createBooking(payload: CreateBookingRequest): Observable<CreateBookingApiResponse> {
    return this.http.post<CreateBookingApiResponse>(`${this.baseUrl}`, payload);
  }

  getMyBookings(): Observable<BookingResponseDto[]> {
    return this.http.get<BookingResponseDto[]>(`${this.baseUrl}/my`);
  }

  cancelMyBooking(bookingId: number): Observable<{ message: string }> {
    return this.http.put<{ message: string }>(`${this.baseUrl}/${bookingId}/cancel`, {});
  }

  getAllBookings(status?: string, massageSearch?: string): Observable<BookingResponseDto[]> {
    let params = new HttpParams();
    if (status && status.trim()) {
      params = params.set('status', status.trim());
    }
    if (massageSearch && massageSearch.trim()) {
      params = params.set('massageSearch', massageSearch.trim());
    }
    return this.http.get<BookingResponseDto[]>(`${this.baseUrl}`, { params });
  }

  updateBookingStatus(bookingId: number, status: string): Observable<BookingResponseDto> {
    return this.http.patch<BookingResponseDto>(`${this.baseUrl}/${bookingId}/status`, { status });
  }
}