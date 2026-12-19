import { HttpClient, HttpHeaders } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { API } from './api.config';
import { Booking, SimulateResult } from './models';
import { UserService } from './user.service';

@Injectable({ providedIn: 'root' })
export class BookingService {
  private readonly http = inject(HttpClient);
  private readonly user = inject(UserService);

  createBooking(showId: number, seatIds: number[], idempotencyKey: string): Observable<Booking> {
    const headers = new HttpHeaders({
      'X-User-Id': this.user.id,
      'Idempotency-Key': idempotencyKey,
    });
    return this.http.post<Booking>(`${API.bookingBaseUrl}/bookings`, { showId, seatIds }, { headers });
  }

  pay(bookingId: string, simulateResult: SimulateResult): Observable<Booking> {
    const headers = new HttpHeaders({ 'X-User-Id': this.user.id });
    return this.http.post<Booking>(
      `${API.bookingBaseUrl}/bookings/${bookingId}/pay`,
      { simulateResult },
      { headers },
    );
  }

  getBooking(bookingId: string): Observable<Booking> {
    return this.http.get<Booking>(`${API.bookingBaseUrl}/bookings/${bookingId}`);
  }
}
