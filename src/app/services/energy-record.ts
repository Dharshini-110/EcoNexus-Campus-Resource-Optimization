import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface EnergyRecord {
  energyRecordId: number;
  energyConsumedKWh: number;
  cost: number;
  recordedAt: string;
  dataSource: string;
  roomId: number;
  roomName?: string;
}

@Injectable({
  providedIn: 'root'
})
export class EnergyRecordService {

  private apiUrl = 'http://localhost:5203/api/energyrecords';

  constructor(private http: HttpClient) {}

  getEnergyRecords(): Observable<EnergyRecord[]> {
    return this.http.get<EnergyRecord[]>(this.apiUrl);
  }

  addEnergyRecord(data: any): Observable<any> {
    return this.http.post(this.apiUrl, data);
  }

  updateEnergyRecord(id: number, data: any): Observable<any> {
    return this.http.put(`${this.apiUrl}/${id}`, data);
  }

  deleteEnergyRecord(id: number): Observable<any> {
    return this.http.delete(`${this.apiUrl}/${id}`);
  }
}
