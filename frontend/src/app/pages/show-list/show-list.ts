import { CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { toApiError } from '../../core/api-error';
import { ShowSummary } from '../../core/models';
import { ShowService } from '../../core/show.service';

@Component({
  selector: 'app-show-list',
  imports: [RouterLink, DatePipe, CurrencyPipe],
  templateUrl: './show-list.html',
  styleUrl: './show-list.css',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ShowList implements OnInit {
  private readonly showService = inject(ShowService);

  protected readonly shows = signal<ShowSummary[]>([]);
  protected readonly loading = signal(true);
  protected readonly error = signal<string | null>(null);
  protected readonly skeletons = [1, 2, 3, 4, 5, 6];

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.error.set(null);

    this.showService.getShows().subscribe({
      next: (shows) => {
        this.shows.set(shows);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(toApiError(err).message);
        this.loading.set(false);
      },
    });
  }

  protected availabilityPercent(show: ShowSummary): number {
    if (show.totalSeats <= 0) {
      return 0;
    }
    return Math.round((show.availableSeats / show.totalSeats) * 100);
  }
}
