import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { EquipmentRequest, EquipmentService } from './equipment';

describe('EquipmentService', () => {
  let service: EquipmentService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(EquipmentService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('updates equipment fields and the assigned room', () => {
    const request: EquipmentRequest = {
      equipmentName: 'Lecture Hall Projector',
      equipmentType: 'Projectors',
      quantity: 2,
      powerRatingWatts: 300,
      isOperational: true,
      isSwitchedOn: false,
      roomId: 8
    };

    service.updateEquipment(12, request).subscribe();

    const update = http.expectOne(
      'http://localhost:5203/api/equipment/12'
    );
    expect(update.request.method).toBe('PUT');
    expect(update.request.body).toEqual(request);
    update.flush({ equipmentId: 12, ...request });
  });
});
