import * as signalR from '@microsoft/signalr'
import { getToken } from '@/utils/auth'

let connection: signalR.HubConnection | null = null

function getHubUrl() {
  if (typeof window !== 'undefined' && window.document?.location?.origin) {
    return `${window.document.location.origin}/hubs/tasks`
  }

  return '/hubs/tasks'
}

export async function ensureSignalRConnection() {
  if (connection && connection.state === signalR.HubConnectionState.Connected) {
    return connection
  }

  connection = new signalR.HubConnectionBuilder()
    .withUrl(getHubUrl(), {
      accessTokenFactory: () => getToken(),
    })
    .withAutomaticReconnect([0, 2000, 5000, 10000])
    .build()

  await connection.start()
  return connection
}

export function getSignalRConnection() {
  return connection
}

export async function stopSignalRConnection() {
  if (connection) {
    await connection.stop()
    connection = null
  }
}
