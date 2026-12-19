import { CurrencyPipe, DatePipe } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  computed,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { toApiError } from '../../core/api-error';
import { MAX_SEATS_PER_BOOKING } from '../../core/api.config';
import { BookingService } from '../../core/booking.service';
import { Seat, ShowDetail } from '../../core/models';
import { ShowService } from '../../core/show.service';

interface SeatRow {
  row: string;
  seats: Seat[];
}

@Component({
  selector: 'app-seat-selection',
  imports: [RouterLink, DatePipe, CurrencyPipe],
  templateUrl: './seat-selection.html',
  styleUrl: './seat-selection.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class SeatSelection {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly showService = inject(ShowService);
  private readonly bookingService = inject(BookingService);
  private readonly destroyRef = inject(DestroyRef);

  private static readonly RefreshIntervalMs = 12_000;

  protected readonly maxSeats = MAX_SEATS_PER_BOOKING;
  protected readonly show = signal<ShowDetail | null>(null);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly selectedIds = signal<number[]>([]);
  protected readonly notice = signal<string | null>(null);
  protected readonly submitError = signal<string | null>(null);
  protected readonly submitting = signal(false);

  private showId = 0;

  private idempotencyKey: string | null = null;
  private pollTimer: ReturnType<typeof setInterval> | null = null;
  private noticeTimer: ReturnType<typeof setTimeout> | null = null;
  private refreshing = false;

  protected readonly selectedSeats = computed(() => {
    const ids = new Set(this.selectedIds());
    return (this.show()?.seats ?? []).filter((seat) => ids.has(seat.id));
  });

  protected readonly total = computed(() =>
    this.selectedSeats().reduce((sum, seat) => sum + seat.price, 0),
  );

  protected readonly rows = computed<SeatRow[]>(() => {
    const grouped = new Map<string, Seat[]>();
    for (const seat of this.show()?.seats ?? []) {
      const row = seat.seatNumber.charAt(0).toUpperCase();
      const list = grouped.get(row) ?? [];
      list.push(seat);
      grouped.set(row, list);
    }

    return [...grouped.entries()]
      .sort(([a], [b]) => a.localeCompare(b))
      .map(([row, seats]) => ({
        row,
        seats: [...seats].sort(
          (a, b) => Number(a.seatNumber.slice(1)) - Number(b.seatNumber.slice(1)),
        ),
      }));
  });

  protected readonly prices = computed(() => {
    const seats = this.show()?.seats ?? [];
    return {
      regular: seats.find((s) => s.category === 'Regular')?.price ?? 0,
      premium: seats.find((s) => s.category === 'Premium')?.price ?? 0,
    };
  });

  constructor() {
    this.route.paramMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      this.showId = Number(params.get('showId'));
      this.selectedIds.set([]);
      this.idempotencyKey = null;
      this.submitError.set(null);
      this.loadShow(true);
    });

    this.pollTimer = setInterval(() => {
      if (!document.hidden && !this.submitting() && !this.refreshing) {
        this.loadShow(false);
      }
    }, SeatSelection.RefreshIntervalMs);

    this.destroyRef.onDestroy(() => {
      if (this.pollTimer) {
        clearInterval(this.pollTimer);
      }
      if (this.noticeTimer) {
        clearTimeout(this.noticeTimer);
      }
    });
  }

  protected reload(): void {
    this.loadShow(true);
  }

  protected toggleSeat(seat: Seat): void {
    if (seat.status !== 'Available' || this.submitting()) {
      return;
    }

    this.submitError.set(null);
    const current = this.selectedIds();

    if (current.includes(seat.id)) {
      this.selectedIds.set(current.filter((id) => id !== seat.id));
      this.idempotencyKey = null;
      return;
    }

    if (current.length >= this.maxSeats) {
      this.showNotice(`You can select up to ${this.maxSeats} seats per booking.`);
      return;
    }

    this.selectedIds.set([...current, seat.id]);
    this.idempotencyKey = null;
  }

  protected isSelected(seat: Seat): boolean {
    return this.selectedIds().includes(seat.id);
  }

  protected seatAria(seat: Seat): string {
    const state = this.isSelected(seat) ? 'selected' : seat.status.toLowerCase();
    return `Seat ${seat.seatNumber}, ${seat.category}, ${seat.price} rupees, ${state}`;
  }

  protected proceed(): void {
    const show = this.show();
    if (!show || this.submitting() || this.selectedIds().length === 0) {
      return;
    }

    if (!show.isBookable) {
      this.submitError.set('Booking for this show is closed.');
      return;
    }

    this.submitting.set(true);
    this.submitError.set(null);

    const key = this.idempotencyKey ?? createIdempotencyKey();
    this.idempotencyKey = key;

    this.bookingService.createBooking(show.id, this.selectedIds(), key).subscribe({
      next: (booking) => {
        this.submitting.set(false);
        this.router.navigate(['/bookings', booking.id]);
      },
      error: (err) => {
        this.submitting.set(false);
        const apiError = toApiError(err);
        this.submitError.set(apiError.message);

        if (apiError.status === 409) {

          this.idempotencyKey = null;
          this.loadShow(false);
        }

      },
    });
  }

  private loadShow(initial: boolean): void {
    if (initial) {
      this.loading.set(true);
      this.loadError.set(null);
    }

    this.refreshing = true;
    this.showService.getShow(this.showId).subscribe({
      next: (show) => {
        this.refreshing = false;
        this.show.set(show);
        this.loading.set(false);
        if (!initial) {
          this.dropUnavailableSelection(show);
        }
      },
      error: (err) => {
        this.refreshing = false;
        if (initial) {
          this.loadError.set(toApiError(err).message);
          this.loading.set(false);
        }
      },
    });
  }

  private dropUnavailableSelection(show: ShowDetail): void {
    const available = new Set(
      show.seats.filter((seat) => seat.status === 'Available').map((seat) => seat.id),
    );
    const current = this.selectedIds();
    const kept = current.filter((id) => available.has(id));

    if (kept.length !== current.length) {
      const removed = current.length - kept.length;
      this.selectedIds.set(kept);
      this.idempotencyKey = null;
      this.showNotice(
        `${removed} selected seat${removed > 1 ? 's are' : ' is'} no longer available and ${removed > 1 ? 'were' : 'was'} removed.`,
      );
    }
  }

  private showNotice(message: string): void {
    this.notice.set(message);
    if (this.noticeTimer) {
      clearTimeout(this.noticeTimer);
    }
    this.noticeTimer = setTimeout(() => this.notice.set(null), 4000);
  }
}

function createIdempotencyKey(): string {
  if (typeof crypto !== 'undefined' && typeof crypto.randomUUID === 'function') {
    return crypto.randomUUID();
  }
  return 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, (c) => {
    const r = (Math.random() * 16) | 0;
    return (c === 'x' ? r : (r & 0x3) | 0x8).toString(16);
  });
}
