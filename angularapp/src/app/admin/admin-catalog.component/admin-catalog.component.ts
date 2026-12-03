import { ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import {
  MassageCatalogService,
  MassageRateDto,
  MassageTypeDto
} from '../../core/services/massage-catalog.service';

@Component({
  selector: 'app-admin-catalog',
  standalone: false,
  templateUrl: './admin-catalog.component.html',
  styleUrl: './admin-catalog.component.css'
})
export class AdminCatalogComponent implements OnInit {
  massageTypes: MassageTypeDto[] = [];
  searchTerm = '';
  includeInactive = true;
  loading = false;
  submitting = false;
  message = '';
  errorMessage = '';

  // Create Massage Type form
  newTypeName = '';
  newTypeDescription = '';
  newTypeIsActive = true;

  // Edit Massage Type inline state
  editingTypeOriginalName: string | null = null;
  editTypeName = '';
  editTypeDescription = '';
  editTypeIsActive = true;

  // Add Rate form (keyed by massageTypeId)
  newRateDuration: Record<number, number> = {};
  newRatePrice: Record<number, number> = {};
  newRateIsActive: Record<number, boolean> = {};

  // Edit Rate inline state
  editingRateKey: string | null = null; // `${massageName}::${currentDurationMinutes}`
  editRateDuration = 60;
  editRatePrice = 0;
  editRateIsActive = true;

  constructor(
    private catalogService: MassageCatalogService,
    private auth: AuthService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.loadTypes();
  }

  loadTypes(): void {
    this.loading = true;
    this.errorMessage = '';
    this.catalogService
      .getTypes(this.searchTerm, this.includeInactive)
      .pipe(
        finalize(() => {
          this.loading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (types) => {
          this.massageTypes = types || [];
          for (const t of this.massageTypes) {
            if (this.newRateDuration[t.massageTypeId] === undefined) {
              this.newRateDuration[t.massageTypeId] = 60;
            }
            if (this.newRatePrice[t.massageTypeId] === undefined) {
              this.newRatePrice[t.massageTypeId] = 1000;
            }
            if (this.newRateIsActive[t.massageTypeId] === undefined) {
              this.newRateIsActive[t.massageTypeId] = true;
            }
          }
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to load catalog.');
          this.cdr.detectChanges();
        }
      });
  }

  createMassageType(): void {
    this.clearFeedback();
    this.submitting = true;
    this.catalogService
      .createType({
        name: this.newTypeName,
        description: this.newTypeDescription,
        isActive: this.newTypeIsActive
      })
      .pipe(
        finalize(() => {
          this.submitting = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (created) => {
          this.message = `Massage type '${created.name}' created.`;
          this.newTypeName = '';
          this.newTypeDescription = '';
          this.newTypeIsActive = true;
          this.loadTypes();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to create massage type.');
          this.cdr.detectChanges();
        }
      });
  }

  startEditType(item: MassageTypeDto): void {
    this.clearFeedback();
    this.editingTypeOriginalName = item.name;
    this.editTypeName = item.name;
    this.editTypeDescription = item.description;
    this.editTypeIsActive = item.isActive;
  }

  cancelEditType(): void {
    this.editingTypeOriginalName = null;
  }

  saveEditType(originalName: string): void {
    this.clearFeedback();
    this.submitting = true;
    this.catalogService
      .updateTypeByName(originalName, {
        name: this.editTypeName,
        description: this.editTypeDescription,
        isActive: this.editTypeIsActive
      })
      .pipe(
        finalize(() => {
          this.submitting = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (updated) => {
          this.message = `Massage type '${updated.name}' updated.`;
          this.editingTypeOriginalName = null;
          this.loadTypes();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to update massage type.');
          this.cdr.detectChanges();
        }
      });
  }

  deleteType(name: string): void {
    this.clearFeedback();
    this.submitting = true;
    this.catalogService
      .deleteTypeByName(name)
      .pipe(
        finalize(() => {
          this.submitting = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (res) => {
          this.message = res?.message || `Massage type '${name}' deleted.`;
          if (this.editingTypeOriginalName === name) {
            this.editingTypeOriginalName = null;
          }
          this.loadTypes();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to delete massage type.');
          this.cdr.detectChanges();
        }
      });
  }

  addRate(item: MassageTypeDto): void {
    this.clearFeedback();
    this.submitting = true;
    this.catalogService
      .addRate({
        massageName: item.name,
        durationMinutes: Number(this.newRateDuration[item.massageTypeId]),
        price: Number(this.newRatePrice[item.massageTypeId]),
        isActive: Boolean(this.newRateIsActive[item.massageTypeId])
      })
      .pipe(
        finalize(() => {
          this.submitting = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (rate) => {
          this.message = `Added ${rate.durationMinutes}-minute rate (₹${rate.price}) to '${item.name}'.`;
          this.loadTypes();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to add duration rate.');
          this.cdr.detectChanges();
        }
      });
  }

  rateKey(massageName: string, durationMinutes: number): string {
    return `${massageName}::${durationMinutes}`;
  }

  startEditRate(massageName: string, rate: MassageRateDto): void {
    this.clearFeedback();
    this.editingRateKey = this.rateKey(massageName, rate.durationMinutes);
    this.editRateDuration = rate.durationMinutes;
    this.editRatePrice = rate.price;
    this.editRateIsActive = rate.isActive;
  }

  cancelEditRate(): void {
    this.editingRateKey = null;
  }

  saveEditRate(massageName: string, currentDurationMinutes: number): void {
    this.clearFeedback();
    this.submitting = true;
    this.catalogService
      .updateRateByMassageName(massageName, currentDurationMinutes, {
        durationMinutes: Number(this.editRateDuration),
        price: Number(this.editRatePrice),
        isActive: Boolean(this.editRateIsActive)
      })
      .pipe(
        finalize(() => {
          this.submitting = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (updated) => {
          this.message = `Updated '${massageName}' ${updated.durationMinutes}-minute rate to ₹${updated.price}.`;
          this.editingRateKey = null;
          this.loadTypes();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to update rate.');
          this.cdr.detectChanges();
        }
      });
  }

  deleteRate(massageName: string, durationMinutes: number): void {
    this.clearFeedback();
    this.submitting = true;
    this.catalogService
      .deleteRateByMassageName(massageName, durationMinutes)
      .pipe(
        finalize(() => {
          this.submitting = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (res) => {
          this.message = res?.message || `Deleted ${durationMinutes}-minute rate.`;
          if (this.editingRateKey === this.rateKey(massageName, durationMinutes)) {
            this.editingRateKey = null;
          }
          this.loadTypes();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to delete rate.');
          this.cdr.detectChanges();
        }
      });
  }

  private clearFeedback(): void {
    this.message = '';
    this.errorMessage = '';
  }
}