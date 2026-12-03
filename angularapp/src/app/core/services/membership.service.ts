import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface MembershipPlanDto {
  membershipPlanId: number;
  name: string;
  description: string;
  monthlyPrice: number;
  validityDays: number;
  totalSlots: number;
  slotDurationMinutes: number;
  totalMinutes: number;
  allowedMassageNames: string[];
  isActive: boolean;
}

export interface CreateMembershipPlanRequest {
  name: string;
  description: string;
  monthlyPrice: number;
  validityDays: number;
  totalSlots: number;
  slotDurationMinutes: number;
  massageNames: string[];
  isActive: boolean;
}

export interface UpdateMembershipPlanRequest {
  name: string;
  description: string;
  monthlyPrice: number;
  validityDays: number;
  totalSlots: number;
  slotDurationMinutes: number;
  massageNames: string[];
  isActive: boolean;
}

export interface SubscribeMembershipRequest {
  planName: string;
  paymentMethod: string;
}

export interface UserMembershipDto {
  userMembershipId: number;
  userId: number;
  customerEmail: string;
  customerPhone: string;
  membershipPlanId: number;
  planName: string;
  allowedMassageNames: string[];
  monthlyPrice: number;
  paymentStatus: string;
  totalSlots: number;
  slotDurationMinutes: number;
  usedSlots: number;
  remainingSlots: number;
  totalMinutes: number;
  usedMinutes: number;
  remainingMinutes: number;
  startsAtUtc: string;
  expiresAtUtc: string;
  isActive: boolean;
  isExpired: boolean;
}

export interface PaymentTransactionDto {
  paymentId: number;
  userId: number;
  customerEmail: string;
  purpose: string;
  userMembershipId?: number | null;
  bookingId?: number | null;
  orderReference: string;
  gatewayTransactionId?: string | null;
  paymentMethod: string;
  amount: number;
  currency: string;
  status: string;
  createdAtUtc: string;
  paidAtUtc?: string | null;
  refundedAtUtc?: string | null;
}

export interface SubscribeMembershipResponseDto {
  membership: UserMembershipDto;
  payment: PaymentTransactionDto;
}

export interface SubscribeApiResponse {
  message: string;
  data: SubscribeMembershipResponseDto;
}

export interface ActiveMembershipResponse {
  hasActiveMembership?: boolean;
  message?: string;
  userMembershipId?: number;
  userId?: number;
  customerEmail?: string;
  customerPhone?: string;
  membershipPlanId?: number;
  planName?: string;
  allowedMassageNames?: string[];
  monthlyPrice?: number;
  paymentStatus?: string;
  totalSlots?: number;
  slotDurationMinutes?: number;
  usedSlots?: number;
  remainingSlots?: number;
  totalMinutes?: number;
  usedMinutes?: number;
  remainingMinutes?: number;
  startsAtUtc?: string;
  expiresAtUtc?: string;
  isActive?: boolean;
  isExpired?: boolean;
}

@Injectable({ providedIn: 'root' })
export class MembershipService {
  private readonly baseUrl = `${environment.apiUrl}/Membership`;

  constructor(private http: HttpClient) {}

  getPlans(search?: string, includeInactive = false): Observable<MembershipPlanDto[]> {
    let params = new HttpParams();
    if (search && search.trim()) {
      params = params.set('search', search.trim());
    }
    if (includeInactive) {
      params = params.set('includeInactive', 'true');
    }
    return this.http.get<MembershipPlanDto[]>(`${this.baseUrl}/plans`, { params });
  }

  createPlan(payload: CreateMembershipPlanRequest): Observable<MembershipPlanDto> {
    return this.http.post<MembershipPlanDto>(`${this.baseUrl}/plans`, payload);
  }

  updatePlanByName(currentName: string, payload: UpdateMembershipPlanRequest): Observable<MembershipPlanDto> {
    return this.http.put<MembershipPlanDto>(
      `${this.baseUrl}/plans/by-name/${encodeURIComponent(currentName)}`,
      payload
    );
  }

  deletePlanByName(name: string): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(
      `${this.baseUrl}/plans/by-name/${encodeURIComponent(name)}`
    );
  }

  subscribe(payload: SubscribeMembershipRequest): Observable<SubscribeApiResponse> {
    return this.http.post<SubscribeApiResponse>(`${this.baseUrl}/subscribe`, payload);
  }

  getMyActiveMembership(): Observable<ActiveMembershipResponse> {
    return this.http.get<ActiveMembershipResponse>(`${this.baseUrl}/my/active`);
  }

  getMyMembershipHistory(): Observable<UserMembershipDto[]> {
    return this.http.get<UserMembershipDto[]>(`${this.baseUrl}/my/history`);
  }

  getAllUserMemberships(planSearch?: string, activeOnly?: boolean): Observable<UserMembershipDto[]> {
    let params = new HttpParams();
    if (planSearch && planSearch.trim()) {
      params = params.set('planSearch', planSearch.trim());
    }
    if (activeOnly !== undefined && activeOnly !== null) {
      params = params.set('activeOnly', String(activeOnly));
    }
    return this.http.get<UserMembershipDto[]>(`${this.baseUrl}/admin/all`, { params });
  }
}