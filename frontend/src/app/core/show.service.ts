import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API } from './api.config';
import { ShowDetail, ShowSummary } from './models';

@Injectable({ providedIn: 'root' })
export class ShowService {
  private readonly http = inject(HttpClient);

  getShows(): Observable<ShowSummary[]> {
    return this.http.get<ShowSummary[]>(`${API.showBaseUrl}/shows`);
  }

  getShow(showId: number): Observable<ShowDetail> {
    return this.http.get<ShowDetail>(`${API.showBaseUrl}/shows/${showId}`);
  }
}
