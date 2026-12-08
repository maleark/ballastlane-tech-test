import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { API_URLS } from './api.config';
import { Equipment, EquipmentPayload } from '../models/equipment.model';

@Injectable({ providedIn: 'root' })
export class EquipmentService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = `${API_URLS.inventory}/equipment`;

  getAll() {
    return this.http.get<Equipment[]>(this.baseUrl);
  }

  create(payload: EquipmentPayload) {
    return this.http.post<Equipment>(this.baseUrl, payload);
  }

  update(id: string, payload: EquipmentPayload) {
    return this.http.put<Equipment>(`${this.baseUrl}/${id}`, payload);
  }

  delete(id: string) {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }
}
