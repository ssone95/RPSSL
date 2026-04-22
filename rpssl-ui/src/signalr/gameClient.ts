import { HubConnectionBuilder, HubConnectionState, LogLevel } from '@microsoft/signalr'
import { getAccessToken } from '../api/v2/http'
import { ENV } from '../env'
import type { GameStateDto } from '../api/v2/types'
import type { HubEventMap, UnsubscribeFn } from './events'

import type { HubConnection } from '@microsoft/signalr'

const baseUrl = ENV.API_BASE_URL

export interface GameClient {
  connect(): Promise<void>
  disconnect(): Promise<void>
  joinGame(gameGuid: string): Promise<GameStateDto>
  leaveGame(gameGuid: string): Promise<void>
  on<E extends keyof HubEventMap>(
    event: E,
    handler: (payload: HubEventMap[E]) => void,
  ): UnsubscribeFn
  onReconnecting(handler: () => void): UnsubscribeFn
  onReconnected(handler: (connectionId?: string) => void): UnsubscribeFn
  onFailed(handler: () => void): UnsubscribeFn
}

class GameClientImpl implements GameClient {
  private connection: HubConnection | null = null
  private startPromise: Promise<void> | null = null
  private intentionalDisconnect = false
  private readonly reconnectingHandlers = new Set<() => void>()
  private readonly reconnectedHandlers = new Set<(id?: string) => void>()
  private readonly failedHandlers = new Set<() => void>()

  private buildConnection(): HubConnection {
    const conn = new HubConnectionBuilder()
      .withUrl(`${baseUrl}/hubs/game`, {
        accessTokenFactory: () => getAccessToken() ?? ''
      })
      .configureLogging(LogLevel.None)
      .withAutomaticReconnect([0, 1000, 2000, 5000, 10000])
      .build()

    conn.onreconnecting(() => {
      this.reconnectingHandlers.forEach((h) => h())
    })

    conn.onreconnected((id) => {
      this.reconnectedHandlers.forEach((h) => h(id))
    })

    conn.onclose(() => {
      if (!this.intentionalDisconnect) {
        this.failedHandlers.forEach((h) => h())
      }
    })

    return conn
  }

  async connect(): Promise<void> {
    if (!this.connection) {
      this.connection = this.buildConnection()
    }
    if (this.connection.state === HubConnectionState.Connected) return
    if (this.startPromise) return this.startPromise
    this.intentionalDisconnect = false
    this.startPromise = this.connection.start().finally(() => {
      this.startPromise = null
    })
    return this.startPromise
  }

  async disconnect(): Promise<void> {
    if (!this.connection) return
    this.intentionalDisconnect = true
    await this.connection.stop()
    this.connection = null
  }

  async joinGame(gameGuid: string): Promise<GameStateDto> {
    if (!this.connection || this.connection.state !== HubConnectionState.Connected) throw new Error('Not connected')
    // signalr-interop
    return this.connection.invoke<GameStateDto>('JoinGameGroup', gameGuid)
  }

  async leaveGame(gameGuid: string): Promise<void> {
    if (!this.connection || this.connection.state !== HubConnectionState.Connected) return
    // signalr-interop
    await this.connection.invoke('LeaveGameGroup', gameGuid)
  }

  on<E extends keyof HubEventMap>(
    event: E,
    handler: (payload: HubEventMap[E]) => void,
  ): UnsubscribeFn {
    if (!this.connection)
      throw new Error('Not connected');

    const captured = this.connection

    // signalr-interop
    const fn = handler as (...args: unknown[]) => void
    captured.on(event, fn)
    return () => {
      captured.off(event, fn)
    }
  }

  onReconnecting(handler: () => void): UnsubscribeFn {
    this.reconnectingHandlers.add(handler)
    return () => {
      this.reconnectingHandlers.delete(handler)
    }
  }

  onReconnected(handler: (connectionId?: string) => void): UnsubscribeFn {
    this.reconnectedHandlers.add(handler)
    return () => {
      this.reconnectedHandlers.delete(handler)
    }
  }

  onFailed(handler: () => void): UnsubscribeFn {
    this.failedHandlers.add(handler)
    return () => {
      this.failedHandlers.delete(handler)
    }
  }
}

export const gameClient: GameClient = new GameClientImpl()
