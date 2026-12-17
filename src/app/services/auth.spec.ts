import { TestBed } from '@angular/core/testing';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { provideHttpClient } from '@angular/common/http';
import { AuthService } from './auth';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('stores the backend token and signed-in user after login', () => {
    let responseRole = '';

    service.login('manager@example.edu', 'valid-password').subscribe(user => {
      responseRole = user.role;
    });

    const request = http.expectOne('http://localhost:5203/api/auth/login');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      username: 'manager@example.edu',
      password: 'valid-password'
    });
    request.flush({
      token: 'signed-jwt',
      appUserId: 7,
      username: 'manager',
      fullName: 'Facility Manager',
      role: 'Facility Manager',
      email: 'manager@example.edu',
      isPrimaryAdministrator: false
    });

    expect(responseRole).toBe('Facility Manager');
    expect(service.token).toBe('signed-jwt');
    expect(service.currentUser?.appUserId).toBe(7);
  });

  it('clears the in-memory session on logout', () => {
    service.logout();

    expect(service.token).toBeNull();
    expect(service.currentUser).toBeNull();
  });

  it('submits each registration role to its approval-backed endpoint', () => {
    const request = {
      fullName: 'Asha Iyer',
      employeeId: 'EMP-100',
      department: 'Computer Applications',
      email: 'asha@example.edu',
      username: 'ashaiyer',
      password: 'StrongPass1!',
      confirmPassword: 'StrongPass1!'
    };

    service.register('Administrator', request).subscribe();
    const administratorRequest = http.expectOne(
      'http://localhost:5203/api/auth/register/administrator'
    );
    expect(administratorRequest.request.body).toEqual(request);
    administratorRequest.flush({ message: 'Pending approval.' });

    service.register('Facility Manager', request).subscribe();
    const managerRequest = http.expectOne(
      'http://localhost:5203/api/auth/register/facility-manager'
    );
    expect(managerRequest.request.body).toEqual(request);
    managerRequest.flush({ message: 'Pending approval.' });
  });
});
