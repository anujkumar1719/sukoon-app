import { ChangeDetectorRef, Component, OnInit } from '@angular/core';
import { finalize } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import {
  MassageCatalogService,
  MassageRateDto,
  MassageTypeDto
} from '../../core/services/massage-catalog.service';

@Component({
  selector: 'app-user-catalog',
  standalone: false,
  templateUrl: './user-catalog.component.html',
  styleUrl: './user-catalog.component.css'
})
export class UserCatalogComponent implements OnInit {
  massageTypes: MassageTypeDto[] = [];
  searchTerm = '';
  loading = false;
  errorMessage = '';

  // Tracks selected duration rate per massageTypeId
  selectedRates: Record<number, MassageRateDto | null> = {};

  constructor(
    private catalogService: MassageCatalogService,
    private auth: AuthService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    this.loadCatalog();
  }

  loadCatalog(): void {
    this.loading = true;
    this.errorMessage = '';
    this.catalogService
      .getTypes(this.searchTerm, false)
      .pipe(
        finalize(() => {
          this.loading = false;
          this.cdr.detectChanges();
        })
      )
      .subscribe({
        next: (types) => {
          this.massageTypes = types || [];
          for (const item of this.massageTypes) {
            if (item.rates && item.rates.length > 0) {
              const existing = this.selectedRates[item.massageTypeId];
              const stillValid = existing
                ? item.rates.find((r) => r.massageRateId === existing.massageRateId)
                : null;
              this.selectedRates[item.massageTypeId] = stillValid || item.rates[0];
            } else {
              this.selectedRates[item.massageTypeId] = null;
            }
          }
          this.cdr.detectChanges();
        },
        error: (err) => {
          this.errorMessage = this.auth.extractErrorMessage(err, 'Failed to load massage catalog.');
          this.cdr.detectChanges();
        }
      });
  }

  clearSearch(): void {
    this.searchTerm = '';
    this.loadCatalog();
  }

  selectRate(massageTypeId: number, rate: MassageRateDto): void {
    this.selectedRates[massageTypeId] = rate;
  }

  getSelectedRate(massageTypeId: number): MassageRateDto | null {
    return this.selectedRates[massageTypeId] || null;
  }
}