# Ultimate Football Dedicated Lobby / Relay Server

Standalone .NET 8 host for the real TCP transport. It runs the same `NetworkLobbyServer` and
protocol sources as the Unity client, so room codes, ready state and host-start behave identically
without Unity.

```bash
dotnet run --project Server/UltimateFootballServer -- 7777
```

Then point the in-game Online screen at `<server-ip>:7777`.

## What it does

- Hosts rooms over real TCP (`TcpNetworkTransport`).
- Validates create/join/leave/ready/start requests through `NetworkLobbyServer`.
- Relays client input to the room host and host snapshots to the other players.
- Removes disconnected clients from rooms and reports the remaining room state.

## Authoritative boundary

The Unity host client still runs `NetworkMatchServer`, so movement, ball physics, score and clock
are server-authoritative from the guest's point of view. A fully centralized dedicated simulation
requires a Unity dedicated-server build of `Assets/_Project/Scripts/Match` because the match engine
depends on Unity physics and transforms; this console host intentionally does not fake that.
