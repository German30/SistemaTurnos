import { Injectable, NgZone, inject, signal } from '@angular/core';
import { Subject } from 'rxjs';
import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';
import { RealtimeTicketEvent } from '../models/api';

export type ConnState = 'idle' | 'connecting' | 'live' | 'down';

/**
 * Canal en tiempo real del hub `/hubs/tickets` (RF-04). El cliente invoca
 * `SubscribeDepartment` / `SubscribeClinic`; el servidor emite `ticketEvent` y
 * `queueChanged`. Reconecta solo y re-suscribe los grupos tras cada reconexión.
 */
@Injectable({ providedIn: 'root' })
export class RealtimeService {
  private readonly auth = inject(AuthService);
  private readonly zone = inject(NgZone);

  private connection: HubConnection | null = null;
  private readonly departments = new Set<number>();
  private readonly clinics = new Set<number>();

  readonly state = signal<ConnState>('idle');
  readonly ticketEvent$ = new Subject<RealtimeTicketEvent>();
  readonly queueChanged$ = new Subject<{ clinicId: number; departmentId: number }>();

  private ensureConnection(): HubConnection {
    if (this.connection) return this.connection;

    this.connection = new HubConnectionBuilder()
      .withUrl(environment.hubUrl, {
        accessTokenFactory: () => this.auth.getToken() ?? '',
      })
      .withAutomaticReconnect([0, 2000, 5000, 10000, 15000])
      .configureLogging(LogLevel.Warning)
      .build();

    this.connection.on('ticketEvent', (evt: RealtimeTicketEvent) =>
      this.zone.run(() => this.ticketEvent$.next(evt)),
    );
    this.connection.on('queueChanged', (payload: { clinicId: number; departmentId: number }) =>
      this.zone.run(() => this.queueChanged$.next(payload)),
    );

    this.connection.onreconnecting(() => this.zone.run(() => this.state.set('connecting')));
    this.connection.onreconnected(() =>
      this.zone.run(() => {
        this.state.set('live');
        void this.resubscribe();
      }),
    );
    this.connection.onclose(() => this.zone.run(() => this.state.set('down')));

    return this.connection;
  }

  private async start(): Promise<void> {
    const conn = this.ensureConnection();
    if (conn.state !== HubConnectionState.Disconnected) return;
    this.state.set('connecting');
    try {
      await conn.start();
      this.state.set('live');
      await this.resubscribe();
    } catch {
      this.state.set('down');
      setTimeout(() => void this.start(), 4000);
    }
  }

  private async resubscribe(): Promise<void> {
    if (!this.connection || this.connection.state !== HubConnectionState.Connected) return;
    for (const id of this.departments) await this.connection.invoke('SubscribeDepartment', id);
    for (const id of this.clinics) await this.connection.invoke('SubscribeClinic', id);
  }

  async watchDepartment(id: number): Promise<void> {
    this.departments.add(id);
    await this.start();
    if (this.connection?.state === HubConnectionState.Connected) {
      await this.connection.invoke('SubscribeDepartment', id);
    }
  }

  async unwatchDepartment(id: number): Promise<void> {
    this.departments.delete(id);
    if (this.connection?.state === HubConnectionState.Connected) {
      await this.connection.invoke('UnsubscribeDepartment', id).catch(() => void 0);
    }
  }

  async watchClinic(id: number): Promise<void> {
    this.clinics.add(id);
    await this.start();
    if (this.connection?.state === HubConnectionState.Connected) {
      await this.connection.invoke('SubscribeClinic', id);
    }
  }

  async unwatchClinic(id: number): Promise<void> {
    this.clinics.delete(id);
    if (this.connection?.state === HubConnectionState.Connected) {
      await this.connection.invoke('UnsubscribeClinic', id).catch(() => void 0);
    }
  }
}
