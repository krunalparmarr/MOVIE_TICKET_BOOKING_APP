import { Injectable, signal } from '@angular/core';

const STORAGE_KEY = 'cinetix-user-id';

@Injectable({ providedIn: 'root' })
export class UserService {
  readonly userId = signal<string>(this.resolveUserId());

  get id(): string {
    return this.userId();
  }

  private resolveUserId(): string {
    try {
      const existing = localStorage.getItem(STORAGE_KEY);
      if (existing) {
        return existing;
      }
      const created = `guest-${randomHex(4)}`;
      localStorage.setItem(STORAGE_KEY, created);
      return created;
    } catch {
      return `guest-${randomHex(4)}`;
    }
  }
}

function randomHex(bytes: number): string {
  const values = new Uint8Array(bytes);
  if (typeof crypto !== 'undefined' && crypto.getRandomValues) {
    crypto.getRandomValues(values);
  } else {
    for (let i = 0; i < bytes; i++) {
      values[i] = Math.floor(Math.random() * 256);
    }
  }
  return Array.from(values, (v) => v.toString(16).padStart(2, '0')).join('');
}
