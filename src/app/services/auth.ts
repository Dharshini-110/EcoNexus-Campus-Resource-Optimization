import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';

export type UserRole = 'Administrator' | 'Facility Manager';

export interface AuthUser {
  appUserId: number;
  username: string;
  fullName: string;
  role: UserRole;
  email: string;
  isPrimaryAdministrator: boolean;
}

export interface RegisterRequest {
  fullName: string;
  employeeId: string;
  department: string;
  email: string;
  username: string;
  password: string;
  confirmPassword: string;
}

export interface RegistrationRequest {
  registrationRequestId: number;
  fullName: string;
  employeeId: string;
  department: string;
  email: string;
  username: string;
  requestedRole: UserRole;
  status: string;
  requestedAt: string;
}

export interface ManagedUser {
  appUserId: number;
  fullName: string;
  employeeId: string;
  department: string;
  email: string;
  username: string;
  role: UserRole;
  isActive: boolean;
  isPrimaryAdministrator: boolean;
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly apiUrl = 'http://localhost:5203/api/auth';
  private accessToken: string | null = null;
  private authenticatedUser: AuthUser | null = null;

  constructor(private readonly http: HttpClient) {}

  get token(): string | null {
    return this.accessToken;
  }

  get currentUser(): AuthUser | null {
    return this.authenticatedUser;
  }

  login(username: string, password: string): Observable<AuthUser> {
    return this.http
      .post<AuthUser & { token: string }>(`${this.apiUrl}/login`, {
        username,
        password
      })
      .pipe(
        tap(response => {
          if (!response.token) {
            throw new Error('The authentication response did not contain a token.');
          }

          this.accessToken = response.token;
          this.authenticatedUser = {
            appUserId: response.appUserId,
            username: response.username,
            fullName: response.fullName,
            role: response.role,
            email: response.email,
            isPrimaryAdministrator: response.isPrimaryAdministrator
          };
        })
      );
  }

  logout(): void {
    this.accessToken = null;
    this.authenticatedUser = null;
  }

  register(
    role: UserRole,
    request: RegisterRequest
  ): Observable<{ message: string }> {
    const endpoint = role === 'Administrator'
      ? 'register/administrator'
      : 'register/facility-manager';
    return this.http.post<{ message: string }>(
      `${this.apiUrl}/${endpoint}`,
      request
    );
  }

  bootstrapAdministrator(
    request: RegisterRequest & { setupKey: string }
  ): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(
      `${this.apiUrl}/bootstrap-administrator`,
      request
    );
  }

  forgotPassword(email: string): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(
      `${this.apiUrl}/forgot-password`,
      { email }
    );
  }

  resetPassword(
    token: string,
    newPassword: string,
    confirmPassword: string
  ): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(
      `${this.apiUrl}/reset-password`,
      { token, newPassword, confirmPassword }
    );
  }

  getRegistrationRequests(): Observable<RegistrationRequest[]> {
    return this.http.get<RegistrationRequest[]>(
      `${this.apiUrl}/registration-requests`
    );
  }

  reviewRegistration(
    id: number,
    approve: boolean,
    rejectionReason?: string
  ): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(
      `${this.apiUrl}/registration-requests/${id}/review`,
      { approve, rejectionReason }
    );
  }

  getUsers(): Observable<ManagedUser[]> {
    return this.http.get<ManagedUser[]>(`${this.apiUrl}/users`);
  }

  setAccountActivation(
    id: number,
    isActive: boolean
  ): Observable<{ appUserId: number; isActive: boolean }> {
    return this.http.put<{ appUserId: number; isActive: boolean }>(
      `${this.apiUrl}/users/${id}/activation`,
      { isActive }
    );
  }

  transferOwnership(newOwnerId: number): Observable<{ message: string }> {
    return this.http.post<{ message: string }>(
      `${this.apiUrl}/transfer-ownership`,
      { newOwnerId }
    );
  }
}
