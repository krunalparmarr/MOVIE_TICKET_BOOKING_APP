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
import { ActivatedRoute, RouterLink } from '@angular/router';
import { toApiError } from '../../core/api-error';
import { BookingService } from '../../core/booking.service';
import { Booking, BookingStatus, SimulateResult } from '../../core/models';

type StatusTone = 'amber' | 'blue' | 'success' | 'danger' | 'muted';
type StatusIcon = 'clock' | 'spinner' | 'check' | 'x' | 'hourglass';

interface StatusMeta {
  title: string;
  tone: StatusTone;
  icon: StatusIcon;
}

@Component({
  selector: 'app-booking-result',
  imports: [RouterLink, DatePipe, CurrencyPipe],
  templateUrl: './booking-result.html',
  styleUrl: './booking-result.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class BookingResult {
  private readonly route = inject(ActivatedRoute);
  private readonly bookingService = inject(BookingService);
  private readonly destroyRef = inject(DestroyRef);

  private static readonly ActiveStatuses: BookingStatus[] = [
    'PendingPayment',
    'Processing',
    'PaymentReceived',
  ];
  private static readonly HoldSeconds = 5 * 60;

  protected readonly booking = signal<Booking | null>(null);
  protected readonly loading = signal(true);
  protected readonly loadError = signal<string | null>(null);
  protected readonly actionError = signal<string | null>(null);
  protected readonly paying = signal<SimulateResult | null>(null);
  protected readonly now = signal(Date.now());

  private bookingId = '';
  private tickTimer: ReturnType<typeof setInterval> | null = null;
  private tickCount = 0;
  private pollInFlight = false;

  protected readonly remainingSeconds = computed(() => {
    const booking = this.booking();
    if (!booking) {
      return 0;
    }
    const endsAt = new Date(booking.holdExpiresAt).getTime();
    return Math.max(0, Math.ceil((endsAt - this.now()) / 1000));
  });

  protected readonly countdown = computed(() => formatSeconds(this.remainingSeconds()));
  protected readonly countdownUrgent = computed(() => this.remainingSeconds() <= 60);
  protected readonly holdProgress = computed(() =>
    Math.min(100, Math.max(0, (this.remainingSeconds() / BookingResult.HoldSeconds) * 100)),
  );

  protected readonly statusMeta = computed<StatusMeta>(() => {
    switch (this.booking()?.status) {
      case 'PendingPayment':
        return { title: 'Complete your payment', tone: 'amber', icon: 'clock' };
      case 'Processing':
        return { title: 'Processing payment…', tone: 'blue', icon: 'spinner' };
      case 'PaymentReceived':
        return { title: 'Payment received — confirming seats', tone: 'blue', icon: 'spinner' };
      case 'Confirmed':
        return { title: 'Booking confirmed', tone: 'success', icon: 'check' };
      case 'Cancelled':
        return { title: 'Payment failed', tone: 'danger', icon: 'x' };
      case 'Expired':
        return { title: 'Hold expired', tone: 'muted', icon: 'hourglass' };
      case 'RefundPending':
        return { title: 'Refund pending', tone: 'danger', icon: 'x' };
      default:
        return { title: 'Booking', tone: 'muted', icon: 'clock' };
    }
  });

  constructor() {
    this.route.paramMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      this.bookingId = params.get('bookingId') ?? '';
      this.booking.set(null);
      this.actionError.set(null);
      this.paying.set(null);
      this.load(true);
    });

    this.tickTimer = setInterval(() => this.tick(), 1000);
    this.destroyRef.onDestroy(() => {
      if (this.tickTimer) {
        clearInterval(this.tickTimer);
      }
    });
  }

  protected reload(): void {
    this.load(true);
  }

  protected pay(result: SimulateResult): void {
    const booking = this.booking();
    if (!booking || this.paying()) {
      return;
    }

    this.paying.set(result);
    this.actionError.set(null);

    this.bookingService.pay(booking.id, result).subscribe({
      next: (updated) => {
        this.paying.set(null);
        this.booking.set(updated);
      },
      error: (err) => {
        this.paying.set(null);
        this.actionError.set(toApiError(err).message);

        this.load(false);
      },
    });
  }

  protected statusLabel(status: BookingStatus): string {
    switch (status) {
      case 'PendingPayment':
        return 'Awaiting payment';
      case 'Processing':
        return 'Processing';
      case 'PaymentReceived':
        return 'Confirming seats';
      case 'Confirmed':
        return 'Confirmed';
      case 'Cancelled':
        return 'Cancelled';
      case 'Expired':
        return 'Expired';
      case 'RefundPending':
        return 'Refund pending';
    }
  }

  protected statusTone(status: BookingStatus): StatusTone {
    switch (status) {
      case 'PendingPayment':
        return 'amber';
      case 'Processing':
      case 'PaymentReceived':
        return 'blue';
      case 'Confirmed':
        return 'success';
      case 'Cancelled':
      case 'RefundPending':
        return 'danger';
      default:
        return 'muted';
    }
  }

  protected shortId(id: string): string {
    return id.slice(0, 8).toUpperCase();
  }

  private tick(): void {
    this.now.set(Date.now());
    this.tickCount++;
    if (this.tickCount % 3 === 0) {
      this.refreshSilently();
    }
  }

  private load(initial: boolean): void {
    if (!this.bookingId) {
      this.loadError.set('No booking was specified.');
      this.loading.set(false);
      return;
    }

    if (initial) {
      this.loading.set(true);
      this.loadError.set(null);
    }

    this.bookingService.getBooking(this.bookingId).subscribe({
      next: (booking) => {
        this.booking.set(booking);
        this.loading.set(false);
      },
      error: (err) => {
        if (initial) {
          this.loadError.set(toApiError(err).message);
          this.loading.set(false);
        }
      },
    });
  }

  private refreshSilently(): void {
    const booking = this.booking();
    if (
      this.pollInFlight ||
      !booking ||
      !BookingResult.ActiveStatuses.includes(booking.status) ||
      this.paying()
    ) {
      return;
    }

    this.pollInFlight = true;
    this.bookingService.getBooking(booking.id).subscribe({
      next: (updated) => {
        this.pollInFlight = false;
        this.booking.set(updated);
      },
      error: () => {
        this.pollInFlight = false;
      },
    });
  }
}

function formatSeconds(totalSeconds: number): string {
  const minutes = Math.floor(totalSeconds / 60);
  const seconds = totalSeconds % 60;
  return `${String(minutes).padStart(2, '0')}:${String(seconds).padStart(2, '0')}`;
}
