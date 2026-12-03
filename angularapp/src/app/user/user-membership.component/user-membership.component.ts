import { ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import {
  ActiveMembershipResponse,
  MembershipPlanDto,
  MembershipService,
  SubscribeMembershipResponseDto,
  UserMembershipDto
} from '../../core/services/membership.service';

@Component({
  selector: 'app-user-membership',
  standalone: false,
  templateUrl: './user-membership.component.html',
  styleUrl: './user-membership.component.css'
})
export class UserMembershipComponent implements OnInit {
  plans: MembershipPlanDto[] = [];
  activeMembership: ActiveMembershipResponse | null = null;
  history: UserMembershipDto[] = [];
  latestOrder: SubscribeMembershipResponseDto | null = null;

  searchTerm = '';
  selectedPaymentMethod: Record<string, string> = {};

  loading = false;
  subscribingPlan: string | null = null;
  message = '';
  errorMessage = '';

  constructor(
    private membershipService: MembershipService,
    private auth: AuthService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.refreshAll();
  }

  refreshAll(): void {
    this.loadPlans();
    this.loadActiveMembership();
    this.loadHistory();
  }

  loadPlans(): void {
    this.loading = true;
    this.errorMessage = '';
    this.membershipService
      .getPlans(this.searchTerm, false)
      .pipe(
        finalize(() => {
          this.loading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (plans) => {
          this.plans = plans || [];
          for (const plan of this.plans) {
            if (!this.selectedPaymentMethod[plan.name]) {
              this.selectedPaymentMethod[plan.name] = 'UPI';
            }
          }
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to load membership plans.');
          this.cdr.detectChanges();
        }
      });
  }

  loadActiveMembership(): void {
    this.membershipService.getMyActiveMembership().subscribe({
      next: (res) => {
        this.activeMembership = res?.userMembershipId ? res : null;
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to check active membership.');
        this.cdr.detectChanges();
      }
    });
  }

  loadHistory(): void {
    this.membershipService.getMyMembershipHistory().subscribe({
      next: (list) => {
        this.history = list || [];
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to load membership history.');
        this.cdr.detectChanges();
      }
    });
  }

  subscribe(plan: MembershipPlanDto): void {
    this.message = '';
    this.errorMessage = '';
    this.latestOrder = null;
    this.subscribingPlan = plan.name;

    const method = this.selectedPaymentMethod[plan.name] || 'UPI';

    this.membershipService
      .subscribe({ planName: plan.name, paymentMethod: method })
      .pipe(
        finalize(() => {
          this.subscribingPlan = null;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (res) => {
          this.message = res?.message || `Subscription order created for ${plan.name}.`;
          this.latestOrder = res?.data || null;
          this.loadActiveMembership();
          this.loadHistory();
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Unable to initiate subscription.');
          this.cdr.detectChanges();
        }
      });
  }

  clearSearch(): void {
    this.searchTerm = '';
    this.loadPlans();
  }
}