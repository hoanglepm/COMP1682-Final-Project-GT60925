import { Injectable } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { SettingsService } from './settings.service';

@Injectable({ providedIn: 'root' })
export class ApiService {
  constructor(
    private readonly http: HttpClient,
    private readonly settings: SettingsService,
  ) {}

  get<T>(path: string): Observable<T> {
    return this.http.get<T>(`${this.settings.apiBaseUrl}${path}`).pipe(catchError(this._handleError));
  }

  post<T>(path: string, body: unknown, options?: { headers?: Record<string, string> }): Observable<T> {
    return this.http.post<T>(`${this.settings.apiBaseUrl}${path}`, body, { headers: options?.headers }).pipe(catchError(this._handleError));
  }

  delete<T>(path: string): Observable<T> {
    return this.http.delete<T>(`${this.settings.apiBaseUrl}${path}`).pipe(catchError(this._handleError));
  }

  private _handleError(err: HttpErrorResponse): Observable<never> {
    const msg = err.error?.detail || err.error?.message || err.message || `HTTP ${err.status}`;
    return throwError(() => new Error(msg));
  }
}
