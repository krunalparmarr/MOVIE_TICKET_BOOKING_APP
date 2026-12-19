export interface ShowSummary {
  id: number;
  movieId: number;
  movieTitle: string;
  description: string;
  durationMinutes: number;
  theaterName: string;
  startTime: string;
  bookingClosesAt: string;
  totalSeats: number;
  availableSeats: number;
  fromPrice: number;
  isBookable: boolean;
}

export type SeatStatus = 'Available' | 'Held' | 'Booked';
export type SeatCategory = 'Regular' | 'Premium';

export interface Seat {
  id: number;
  seatNumber: string;
  category: SeatCategory;
  price: number;
  status: SeatStatus;
}

export interface ShowDetail {
  id: number;
  movieId: number;
  movieTitle: string;
  description: string;
  durationMinutes: number;
  theaterName: string;
  startTime: string;
  bookingClosesAt: string;
  isBookable: boolean;
  seats: Seat[];
}

export type BookingStatus =
  | 'PendingPayment'
  | 'Processing'
  | 'PaymentReceived'
  | 'Confirmed'
  | 'Cancelled'
  | 'Expired'
  | 'RefundPending';

export interface BookingSeat {
  seatId: number;
  seatNumber: string;
  category: SeatCategory;
  unitPrice: number;
}

export interface Booking {
  id: string;
  userId: string;
  showId: number;
  movieTitle: string;
  theaterName: string;
  showStartTime: string;
  status: BookingStatus;
  message: string;
  totalAmount: number;
  holdExpiresAt: string;
  createdAt: string;
  paidAt: string | null;
  confirmedAt: string | null;
  cancelledAt: string | null;
  paymentReference: string | null;
  lastError: string | null;
  seats: BookingSeat[];
}

export type SimulateResult = 'Success' | 'Failure';
