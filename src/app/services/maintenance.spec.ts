import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { MaintenanceService } from './maintenance';

describe('MaintenanceService', () => {
  let service: MaintenanceService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(MaintenanceService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('posts maintenance reports to the backend', () => {
    const report = {
      equipmentId: 12,
      description: 'Fan motor is damaged.',
      expectedRepairDurationHours: 8,
      expectedCompletionDate: '2026-11-20'
    };

    service.createReport(report).subscribe();

    const request = http.expectOne('http://localhost:5203/api/maintenance');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(report);
    request.flush({});
  });

  it('sends workflow status updates to the backend', () => {
    service.updateStatus(7, 'Approved').subscribe();

    const request = http.expectOne(
      'http://localhost:5203/api/maintenance/7/status'
    );
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ status: 'Approved' });
    request.flush({
      maintenanceReportId: 7,
      status: 'Approved',
      updatedAt: '2026-11-12T10:00:00.000Z'
    });
  });
});
