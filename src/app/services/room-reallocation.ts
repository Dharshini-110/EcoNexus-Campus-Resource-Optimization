import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface ReallocationOption {
  roomId: number;
  roomName: string;
  roomType: string;
  capacity: number;
  currentOccupancy: number;
  availableSeats: number;
  buildingId: number;
  buildingName: string;
}

export interface RoomReallocation {
  roomReallocationRequestId: number;
  sourceRoomId: number;
  sourceRoomName: string;
  targetRoomId: number;
  targetRoomName: string;
  requestedOccupants: number;
  reason: string;
  status: string;
  requestedAt: string;
  requesterName: string;
  reviewNote?: string | null;
}

@Injectable({ providedIn: 'root' })
export class RoomReallocationService {
  private readonly apiUrl = 'http://localhost:5203/api';

  constructor(private readonly http: HttpClient) {}

  getOptions(sourceRoomId: number): Observable<ReallocationOption[]> {
    return this.http.get<ReallocationOption[]>(
      `${this.apiUrl}/rooms/${sourceRoomId}/reallocation-options`
    );
  }

  getRequests(): Observable<RoomReallocation[]> {
    return this.http.get<RoomReallocation[]>(
      `${this.apiUrl}/roomreallocations`
    );
  }

  createRequest(
    sourceRoomId: number,
    targetRoomId: number,
    reason: string
  ): Observable<RoomReallocation> {
    return this.http.post<RoomReallocation>(
      `${this.apiUrl}/roomreallocations`,
      { sourceRoomId, targetRoomId, reason }
    );
  }

  reviewRequest(
    id: number,
    approve: boolean,
    reviewNote?: string
  ): Observable<{ message: string; status: string }> {
    return this.http.post<{ message: string; status: string }>(
      `${this.apiUrl}/roomreallocations/${id}/review`,
      { approve, reviewNote }
    );
  }
}
