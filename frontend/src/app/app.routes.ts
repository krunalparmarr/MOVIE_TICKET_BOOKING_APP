import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'shows' },
  {
    path: 'shows',
    title: 'Now Showing · CineTix',
    loadComponent: () => import('./pages/show-list/show-list').then((m) => m.ShowList),
  },
  {
    path: 'shows/:showId/seats',
    title: 'Select Seats · CineTix',
    loadComponent: () => import('./pages/seat-selection/seat-selection').then((m) => m.SeatSelection),
  },
  {
    path: 'bookings/:bookingId',
    title: 'Booking · CineTix',
    loadComponent: () => import('./pages/booking-result/booking-result').then((m) => m.BookingResult),
  },
  { path: '**', redirectTo: 'shows' },
];
