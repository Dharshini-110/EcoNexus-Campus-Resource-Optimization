import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { EnergyOptimizationService } from './energy-optimization';

describe('EnergyOptimizationService', () => {
  let service: EnergyOptimizationService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(EnergyOptimizationService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('requests recommendations using the requested saved hours', () => {
    let responseHours = 0;

    service.getRecommendations(2.5).subscribe(summary => {
      responseHours = summary.savedHours;
    });

    const request = http.expectOne(request =>
      request.url === 'http://localhost:5203/api/energyoptimization/recommendations' &&
      request.params.get('savedHours') === '2.5'
    );
    expect(request.request.method).toBe('GET');
    request.flush({
      electricityRatePerKWh: 7.5,
      savedHours: 2.5,
      totalEquipmentPowerKW: 0.5,
      totalEnergySavedKWh: 1.25,
      totalCostSaved: 9.38,
      recommendations: [],
      highConsumptionRooms: []
    });

    expect(responseHours).toBe(2.5);
  });
});
