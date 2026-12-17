import { HttpClient, HttpParams } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface EnergyRecommendation {
  equipmentId: number;
  equipmentName: string;
  equipmentType: string;
  roomId: number;
  roomName: string;
  quantity: number;
  powerRatingWatts: number;
  savedHours: number;
  energySavedKWh: number;
  costSaved: number;
  recommendation: string;
}

export interface HighConsumptionRoom {
  roomId: number;
  roomName: string;
  current24HourKWh: number;
  baselineDailyAverageKWh: number;
  isUnusuallyHigh: boolean;
}

export interface EnergyOptimizationSummary {
  electricityRatePerKWh: number;
  savedHours: number;
  totalEquipmentPowerKW: number;
  totalEnergySavedKWh: number;
  totalCostSaved: number;
  recommendations: EnergyRecommendation[];
  highConsumptionRooms: HighConsumptionRoom[];
}

@Injectable({
  providedIn: 'root'
})
export class EnergyOptimizationService {
  private readonly apiUrl = 'http://localhost:5203/api/energyoptimization';

  constructor(private http: HttpClient) {}

  getRecommendations(savedHours: number): Observable<EnergyOptimizationSummary> {
    const params = new HttpParams().set('savedHours', savedHours);
    return this.http.get<EnergyOptimizationSummary>(
      `${this.apiUrl}/recommendations`,
      { params }
    );
  }
}
