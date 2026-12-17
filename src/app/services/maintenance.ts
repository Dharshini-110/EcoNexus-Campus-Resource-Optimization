import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export type MaintenanceStatus =
  | 'Reported'
  | 'Approved'
  | 'In Progress'
  | 'Completed';

export interface MaintenanceReport {
  maintenanceReportId: number;
  description: string;
  expectedRepairDurationHours: number;
  expectedCompletionDate: string;
  status: MaintenanceStatus;
  createdAt: string;
  updatedAt: string;
  completedAt?: string;
  equipmentId: number;
  equipmentName: string;
  roomId: number;
  roomName: string;
  reportedByUserId: number;
  reportedByName: string;
  approvedByUserId?: number;
}

export interface CreateMaintenanceReport {
  equipmentId: number;
  description: string;
  expectedRepairDurationHours: number;
  expectedCompletionDate: string;
}

@Injectable({
  providedIn: 'root'
})
export class MaintenanceService {
  private readonly apiUrl = 'http://localhost:5203/api/maintenance';

  constructor(private http: HttpClient) {}

  getReports(): Observable<MaintenanceReport[]> {
    return this.http.get<MaintenanceReport[]>(this.apiUrl);
  }

  createReport(report: CreateMaintenanceReport): Observable<MaintenanceReport> {
    return this.http.post<MaintenanceReport>(this.apiUrl, report);
  }

  updateStatus(
    id: number,
    status: MaintenanceStatus
  ): Observable<Pick<MaintenanceReport, 'maintenanceReportId' | 'status' | 'updatedAt'>> {
    return this.http.put<Pick<MaintenanceReport, 'maintenanceReportId' | 'status' | 'updatedAt'>>(
      `${this.apiUrl}/${id}/status`,
      { status }
    );
  }
}
