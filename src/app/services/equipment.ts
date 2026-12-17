import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface Equipment {
  equipmentId: number;
  equipmentName: string;
  equipmentType: string;
  quantity: number;
  powerRatingWatts: number;
  isOperational: boolean;
  isSwitchedOn: boolean;
  roomId: number;
  roomName?: string;
  hasActiveMaintenanceReport?: boolean;
}

export interface EquipmentRequest {
  equipmentName: string;
  equipmentType: string;
  quantity: number;
  powerRatingWatts: number;
  isOperational: boolean;
  isSwitchedOn: boolean;
  roomId: number;
}

@Injectable({
  providedIn: 'root'
})
export class EquipmentService {

  private apiUrl = 'http://localhost:5203/api/equipment';

  constructor(private http: HttpClient) {}

  getEquipment(): Observable<Equipment[]> {
    return this.http.get<Equipment[]>(this.apiUrl);
  }

  addEquipment(data: EquipmentRequest): Observable<Equipment> {
    return this.http.post<Equipment>(this.apiUrl, data);
  }

  updateEquipment(id: number, data: EquipmentRequest): Observable<Equipment> {
    return this.http.put<Equipment>(`${this.apiUrl}/${id}`, data);
  }

  deleteEquipment(id: number): Observable<any> {
    return this.http.delete(`${this.apiUrl}/${id}`);
  }

  toggleEquipment(id: number): Observable<any> {
    return this.http.put(`${this.apiUrl}/${id}/toggle`, {});
  }
}
