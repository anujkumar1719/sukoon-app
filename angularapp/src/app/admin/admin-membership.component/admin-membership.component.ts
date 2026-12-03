import { ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import {
  MassageCatalogService,
  MassageTypeDto
} from '../../core/services/massage-catalog.service';
import {
  MembershipPlanDto,
  MembershipService,
  UserMembershipDto
} from '../../core/services/membership.service';

@Component({
  selector: 'app-admin-membership',
  standalone: false,
  templateUrl: './admin-membership.component.html',
  styleUrl: './admin-membership.component.css'
})
export class AdminMembershipComponent implements OnInit {
  plans: MembershipPlanDto[] = [];
  subscriptions: UserMembershipDto[] = [];
  availableMassages: MassageTypeDto[] = [];

  planSearch = '';
  includeInactive = true;
  subPlanSearch = '';
  activeOnlySubscriptions = false;

  loadingPlans = false;
  loadingSubscriptions = false;
  submitting = false;
  message = '';
  errorMessage = '';

  // Create Plan form
  newName = '';
  newDescription = '';
  newMonthlyPrice = 2999;
  newValidityDays = 30;
  newTotalSlots = 4;
  newSlotDurationMinutes = 60;
  newSelectedMassages: Record<string, boolean> = {};
  newIsActive = true;

  // Edit Plan inline state
  editingOriginalName: string | null = null;
  editName = '';
  editDescription = '';
  editMonthlyPrice = 0;
  editValidityDays = 30;
  editTotalSlots = 1;
  editSlotDurationMinutes = 60;
  editSelectedMassages: Record<string, boolean> = {};
  editIsActive = true;

  constructor(
    private membershipService: MembershipService,
    private catalogService: MassageCatalogService,
    private auth: AuthService,
    private router: Router,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.loadMassages();
    this.loadPlans();
    this.loadSubscriptions();
  }

  get computedNewMinutes(): number {
    return (Number(this.newTotalSlots) || 0) * (Number(this.newSlotDurationMinutes) || 0);
  }

  get computedEditMinutes(): number {
    return (Number(this.editTotalSlots) || 0) * (Number(this.editSlotDurationMinutes) || 0);
  }

  backToDashboard(): void {
    this.router.navigate(['/admin/dashboard']);
  }

  loadMassages(): void {
    this.catalogService.getTypes(undefined, true).subscribe({
      next: (types) => {
        this.availableMassages = types || [];
        this.cdr.detectChanges();
      },
      error: (err) => {
        this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to load massage types.');
        this.cdr.detectChanges();
      }
    });
  }

  private getSelectedNames(selectionMap: Record<string, boolean>): string[] {
    return Object.keys(selectionMap).filter((name) => Boolean(selectionMap[name]));
  }

  loadPlans(): void {
    this.loadingPlans = true;
    this.errorMessage = '';
    this.membershipService
      .getPlans(this.planSearch, this.includeInactive)
      .pipe(
        finalize(() => {
          this.loadingPlans = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (plans) => {
          this.plans = plans || [];
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to load membership plans.');
          this.cdr.detectChanges();
        }
      });
  }

  createPlan(): void {
    this.clearFeedback();
    const selectedMassages = this.getSelectedNames(this.newSelectedMassages);
    if (selectedMassages.length === 0) {
      this.errorMessage = 'Please select at least one massage type for this membership plan.';
      return;
    }

    this.submitting = true;
    this.membershipService
      .createPlan({
        name: this.newName,
        description: this.newDescription,
        monthlyPrice: Number(this.newMonthlyPrice),
        validityDays: Number(this.newValidityDays),
        totalSlots: Number(this.newTotalSlots),
        slotDurationMinutes: Number(this.newSlotDurationMinutes),
        massageNames: selectedMassages,
        isActive: Boolean(this.newIsActive)
      })
      .pipe(
        finalize(() => {
          this.submitting = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (created) => {
          this.message = `Membership plan '${created.name}' created for: ${created.allowedMassageNames.join(', ')}.`;
          this.newName = '';
          this.newDescription = '';
          this.newMonthlyPrice = 2999;
          this.newValidityDays = 30;
          this.newTotalSlots = 4;
          this.newSlotDurationMinutes = 60;
          this.newSelectedMassages = {};
          this.newIsActive = true;
          this.loadPlans();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to create membership plan.');
          this.cdr.detectChanges();
        }
      });
  }

  startEditPlan(plan: MembershipPlanDto): void {
    this.clearFeedback();
    this.editingOriginalName = plan.name;
    this.editName = plan.name;
    this.editDescription = plan.description;
    this.editMonthlyPrice = plan.monthlyPrice;
    this.editValidityDays = plan.validityDays;
    this.editTotalSlots = plan.totalSlots;
    this.editSlotDurationMinutes = plan.slotDurationMinutes;
    this.editIsActive = plan.isActive;
    this.editSelectedMassages = {};
    for (const name of plan.allowedMassageNames || []) {
      this.editSelectedMassages[name] = true;
    }
  }

  cancelEditPlan(): void {
    this.editingOriginalName = null;
  }

  saveEditPlan(originalName: string): void {
    this.clearFeedback();
    const selectedMassages = this.getSelectedNames(this.editSelectedMassages);
    if (selectedMassages.length === 0) {
      this.errorMessage = 'Please select at least one massage type for this membership plan.';
      return;
    }

    this.submitting = true;
    this.membershipService
      .updatePlanByName(originalName, {
        name: this.editName,
        description: this.editDescription,
        monthlyPrice: Number(this.editMonthlyPrice),
        validityDays: Number(this.editValidityDays),
        totalSlots: Number(this.editTotalSlots),
        slotDurationMinutes: Number(this.editSlotDurationMinutes),
        massageNames: selectedMassages,
        isActive: Boolean(this.editIsActive)
      })
      .pipe(
        finalize(() => {
          this.submitting = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (updated) => {
          this.message = `Membership plan '${updated.name}' updated.`;
          this.editingOriginalName = null;
          this.loadPlans();
          this.loadSubscriptions();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to update membership plan.');
          this.cdr.detectChanges();
        }
      });
  }

  deletePlan(name: string): void {
    this.clearFeedback();
    this.submitting = true;
    this.membershipService
      .deletePlanByName(name)
      .pipe(
        finalize(() => {
          this.submitting = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (res) => {
          this.message = res?.message || `Plan '${name}' processed.`;
          if (this.editingOriginalName === name) {
            this.editingOriginalName = null;
          }
          this.loadPlans();
          this.loadSubscriptions();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to delete membership plan.');
          this.cdr.detectChanges();
        }
      });
  }

  loadSubscriptions(): void {
    this.loadingSubscriptions = true;
    this.errorMessage = '';
    this.membershipService
      .getAllUserMemberships(
        this.subPlanSearch,
        this.activeOnlySubscriptions ? true : undefined
      )
      .pipe(
        finalize(() => {
          this.loadingSubscriptions = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (list) => {
          this.subscriptions = list || [];
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to load subscriber memberships.');
          this.cdr.detectChanges();
        }
      });
  }

  private clearFeedback(): void {
    this.message = '';
    this.errorMessage = '';
  }
}