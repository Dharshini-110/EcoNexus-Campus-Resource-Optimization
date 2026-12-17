import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface Room {
  roomId: number;
  roomName: string;
  roomType: string;
  capacity: number;
  currentOccupancy?: number;
  unrecordedOccupancy?: number;
  recordedOccupantCount?: number;
  isOccupied: boolean;
  buildingId: number;
  departmentId: number;
  buildingName?: string;
  departmentName?: string;
}

export interface RoomOccupant {
  roomOccupantId: number;
  fullName: string;
  campusId: string;
  department: string;
  roomId: number;
  createdAt: string;
}

export interface RoomOccupantRoster {
  roomId: number;
  capacity: number;
  currentOccupancy: number;
  unrecordedOccupancy: number;
  recordedOccupantCount: number;
  occupants: RoomOccupant[];
}

export interface RoomOccupantRequest {
  fullName: string;
  campusId: string;
  department: string;
}

@Injectable({
  providedIn: 'root'
})
export class RoomService {

  private apiUrl = 'http://localhost:5203/api/rooms';

  constructor(private http: HttpClient) {}

  getRooms(): Observable<Room[]> {
    return this.http.get<Room[]>(this.apiUrl);
  }

  addRoom(data: any): Observable<any> {
    return this.http.post(this.apiUrl, data);
  }

  updateRoom(id: number, data: any): Observable<any> {
    return this.http.put(`${this.apiUrl}/${id}`, data);
  }

  updateOccupancy(id: number, currentOccupancy: number): Observable<any> {
    return this.http.put(`${this.apiUrl}/${id}/occupancy`, { currentOccupancy });
  }

  getOccupants(roomId: number): Observable<RoomOccupantRoster> {
    return this.http.get<RoomOccupantRoster>(
      `${this.apiUrl}/${roomId}/occupants`
    );
  }

  addOccupant(
    roomId: number,
    occupant: RoomOccupantRequest
  ): Observable<RoomOccupant> {
    return this.http.post<RoomOccupant>(
      `${this.apiUrl}/${roomId}/occupants`,
      occupant
    );
  }

  markOccupantDeparted(
    roomId: number,
    occupantId: number
  ): Observable<void> {
    return this.http.delete<void>(
      `${this.apiUrl}/${roomId}/occupants/${occupantId}`
    );
  }

  deleteRoom(id: number): Observable<any> {
    return this.http.delete(`${this.apiUrl}/${id}`);
  }
}
