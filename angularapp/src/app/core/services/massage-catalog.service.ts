import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';

export interface MassageRateDto {
  massageRateId: number;
  massageTypeId: number;
  massageName: string;
  durationMinutes: number;
  price: number;
  isActive: boolean;
}

export interface MassageTypeDto {
  massageTypeId: number;
  name: string;
  description: string;
  isActive: boolean;
  rates: MassageRateDto[];
}

export interface CreateMassageTypeRequest {
  name: string;
  description: string;
  isActive: boolean;
}

export interface UpdateMassageTypeRequest {
  name: string;
  description: string;
  isActive: boolean;
}

export interface CreateMassageRateRequest {
  massageName: string;
  durationMinutes: number;
  price: number;
  isActive: boolean;
}

export interface UpdateMassageRateRequest {
  durationMinutes: number;
  price: number;
  isActive: boolean;
}

@Injectable({ providedIn: 'root' })
export class MassageCatalogService {
  private readonly baseUrl = `${environment.apiUrl}/MassageCatalog`;

  constructor(private http: HttpClient) {}

  getTypes(search?: string, includeInactive = false): Observable<MassageTypeDto[]> {
    let params = new HttpParams();
    if (search && search.trim()) {
      params = params.set('search', search.trim());
    }
    if (includeInactive) {
      params = params.set('includeInactive', 'true');
    }
    return this.http.get<MassageTypeDto[]>(`${this.baseUrl}/types`, { params });
  }

  getTypeByName(name: string, includeInactive = false): Observable<MassageTypeDto> {
    let params = new HttpParams();
    if (includeInactive) {
      params = params.set('includeInactive', 'true');
    }
    return this.http.get<MassageTypeDto>(
      `${this.baseUrl}/types/by-name/${encodeURIComponent(name)}`,
      { params }
    );
  }

  createType(payload: CreateMassageTypeRequest): Observable<MassageTypeDto> {
    return this.http.post<MassageTypeDto>(`${this.baseUrl}/types`, payload);
  }

  updateTypeByName(currentName: string, payload: UpdateMassageTypeRequest): Observable<MassageTypeDto> {
    return this.http.put<MassageTypeDto>(
      `${this.baseUrl}/types/by-name/${encodeURIComponent(currentName)}`,
      payload
    );
  }

  deleteTypeByName(name: string): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(
      `${this.baseUrl}/types/by-name/${encodeURIComponent(name)}`
    );
  }

  addRate(payload: CreateMassageRateRequest): Observable<MassageRateDto> {
    return this.http.post<MassageRateDto>(`${this.baseUrl}/rates`, payload);
  }

  updateRateByMassageName(
    massageName: string,
    currentDurationMinutes: number,
    payload: UpdateMassageRateRequest
  ): Observable<MassageRateDto> {
    return this.http.put<MassageRateDto>(
      `${this.baseUrl}/rates/by-name/${encodeURIComponent(massageName)}/${currentDurationMinutes}`,
      payload
    );
  }

  deleteRateByMassageName(massageName: string, durationMinutes: number): Observable<{ message: string }> {
    return this.http.delete<{ message: string }>(
      `${this.baseUrl}/rates/by-name/${encodeURIComponent(massageName)}/${durationMinutes}`
    );
  }
}