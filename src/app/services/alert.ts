import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface Alert {
alertId: number;
title: string;
description: string;
severity: 'Critical' | 'Warning' | 'Information';
category: string;
status: 'Open' | 'Acknowledged' | 'Resolved';
sourceType: string;
sourceId: number;
createdAt: string;
}

export interface AlertRequest {
title: string;
description: string;
severity: 'Critical' | 'Warning' | 'Information';
category: string;
sourceType: string;
sourceId: number;
}

@Injectable({
providedIn: 'root'
})
export class AlertService {

private apiUrl = 'http://localhost:5203/api/alerts';

constructor(private http: HttpClient) {}

getAlerts(): Observable<Alert[]> {
return this.http.get<Alert[]>(this.apiUrl);
}

createAlert(request: AlertRequest): Observable<any> {
return this.http.post(this.apiUrl, request);
}

acknowledgeAlert(id: number): Observable<Alert> {
return this.http.put<Alert>(
`${this.apiUrl}/${id}/acknowledge`, {}
);
}

resolveAlert(id: number): Observable<Alert> {
return this.http.put<Alert>(
`${this.apiUrl}/${id}/resolve`, {}
);
}
}
