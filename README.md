# SPACE 2026 Technical Assessment

C# .NET console application that guides astronauts through a cosmic map to the Space Station.

## Run

```powershell
dotnet run --project .\SpaceMission.csproj
```

You can enter the dimensions and map interactively, or pipe input in this shape:

```text
Map rows: 5
Map columns: 7
Cosmic map:
S1  0  X  0  0  0  S2
X   0  0  0  0  X  0
X   X  0  X  0  X  0
0   X  X  0  0  X  0
0   X  X  0  0  0  F
```

## Notes

- Supports `S1`, `S2`, `S3`, `F`, `O`, `0`, `X`, and bonus debris symbol `D`.
- Uses Dijkstra's algorithm so normal cells cost `1` and debris cells cost `2`.
- When a route crosses debris, the output shows both total path cost and physical move count.
- Failed astronauts are printed first, then successful astronauts are sorted by shortest distance.
- The path display marks only route cells with `*`; astronauts and the Space Station remain visible.