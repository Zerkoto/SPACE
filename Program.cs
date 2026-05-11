using System.Text.RegularExpressions;

try
{
    var input = ConsoleInput.Read();
    var map = CosmicMap.Parse(input);
    var planner = new MissionPlanner(new DijkstraPathfinder());
    var results = planner.Plan(map);

    foreach (var result in results)
    {
        Console.WriteLine(result.Format(map));
        Console.WriteLine();
    }
}
catch (Exception ex)
{
    Console.Error.WriteLine($"Error: {ex.Message}");
    Environment.ExitCode = 1;
}

internal static partial class ConsoleInput
{
    public static IReadOnlyList<string> Read()
    {
        if (Console.IsInputRedirected)
        {
            return ReadRedirectedInput();
        }

        Console.Write("Map rows: ");
        var rowsLine = Console.ReadLine() ?? string.Empty;

        Console.Write("Map columns: ");
        var columnsLine = Console.ReadLine() ?? string.Empty;

        var rows = FirstInteger(rowsLine) ?? throw new FormatException("Map rows must contain a number.");
        var lines = new List<string> { rowsLine, columnsLine };

        Console.WriteLine("Cosmic map:");
        for (var i = 0; i < rows; i++)
        {
            lines.Add(Console.ReadLine() ?? string.Empty);
        }

        return lines;
    }

    private static IReadOnlyList<string> ReadRedirectedInput()
    {
        var lines = new List<string>();
        string? line;

        while ((line = Console.ReadLine()) is not null)
        {
            if (!string.IsNullOrWhiteSpace(line))
            {
                lines.Add(line);
            }
        }

        return lines;
    }

    private static int? FirstInteger(string line)
    {
        var match = IntegerRegex().Match(line);
        return match.Success ? int.Parse(match.Value) : null;
    }

    [GeneratedRegex(@"\d+")]
    private static partial Regex IntegerRegex();
}

internal sealed class MissionPlanner(IPathfinder pathfinder)
{
    public IReadOnlyList<MissionResult> Plan(CosmicMap map)
    {
        return map.Astronauts
            .Select(astronaut => pathfinder.FindPath(map, astronaut))
            .OrderByDescending(result => !result.IsSuccess)
            .ThenBy(result => result.Distance ?? int.MaxValue)
            .ThenBy(result => result.Astronaut.Id, StringComparer.Ordinal)
            .ToList();
    }
}

internal interface IPathfinder
{
    MissionResult FindPath(CosmicMap map, Astronaut astronaut);
}

internal sealed class DijkstraPathfinder : IPathfinder
{
    private static readonly Position[] Directions =
    [
        new(-1, 0),
        new(1, 0),
        new(0, -1),
        new(0, 1)
    ];

    public MissionResult FindPath(CosmicMap map, Astronaut astronaut)
    {
        var distance = new Dictionary<Position, int> { [astronaut.Position] = 0 };
        var previous = new Dictionary<Position, Position>();
        var queue = new PriorityQueue<Position, int>();
        queue.Enqueue(astronaut.Position, 0);

        while (queue.Count > 0)
        {
            var current = queue.Dequeue();
            var currentDistance = distance[current];

            if (current == map.SpaceStation)
            {
                return MissionResult.Success(astronaut, currentDistance, BuildPath(previous, current));
            }

            foreach (var direction in Directions)
            {
                var next = current + direction;

                if (!map.Contains(next) || !map.IsPassable(next))
                {
                    continue;
                }

                var nextDistance = currentDistance + map.MovementCost(next);
                if (distance.TryGetValue(next, out var knownDistance) && knownDistance <= nextDistance)
                {
                    continue;
                }

                distance[next] = nextDistance;
                previous[next] = current;
                queue.Enqueue(next, nextDistance);
            }
        }

        return MissionResult.Failure(astronaut);
    }

    private static IReadOnlyList<Position> BuildPath(
        IReadOnlyDictionary<Position, Position> previous,
        Position destination)
    {
        var path = new List<Position> { destination };
        var current = destination;

        while (previous.TryGetValue(current, out var parent))
        {
            path.Add(parent);
            current = parent;
        }

        path.Reverse();
        return path;
    }
}

internal sealed class CosmicMap
{
    private static readonly Regex IntegerRegex = new(@"\d+", RegexOptions.Compiled);
    private readonly string[,] _cells;

    private CosmicMap(string[,] cells, Position spaceStation, IReadOnlyList<Astronaut> astronauts)
    {
        _cells = cells;
        SpaceStation = spaceStation;
        Astronauts = astronauts;
        Rows = cells.GetLength(0);
        Columns = cells.GetLength(1);
    }

    public int Rows { get; }
    public int Columns { get; }
    public Position SpaceStation { get; }
    public IReadOnlyList<Astronaut> Astronauts { get; }

    public static CosmicMap Parse(IReadOnlyList<string> input)
    {
        if (input.Count < 3)
        {
            throw new FormatException("Input must include rows, columns, and the cosmic map.");
        }

        var rowIndex = FindNextIntegerLine(input, 0);
        var columnIndex = FindNextIntegerLine(input, rowIndex + 1);
        var rows = FirstInteger(input[rowIndex]);
        var columns = FirstInteger(input[columnIndex]);

        if (rows is < 2 or > 100)
        {
            throw new FormatException("M must be between 2 and 100.");
        }

        if (columns is < 2 or > 100)
        {
            throw new FormatException("N must be between 2 and 100.");
        }

        var mapLines = input
            .Skip(columnIndex + 1)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .Select(line => line.Split(' ', StringSplitOptions.RemoveEmptyEntries))
            .Where(tokens => tokens.Length == columns)
            .Take(rows)
            .ToArray();

        if (mapLines.Length != rows)
        {
            throw new FormatException($"Expected {rows} map rows with {columns} symbols each.");
        }

        return FromTokens(mapLines, rows, columns);
    }

    public bool Contains(Position position)
    {
        return position.Row >= 0
            && position.Row < Rows
            && position.Column >= 0
            && position.Column < Columns;
    }

    public bool IsPassable(Position position)
    {
        return _cells[position.Row, position.Column] != "X";
    }

    public int MovementCost(Position position)
    {
        return _cells[position.Row, position.Column] == "D" ? 2 : 1;
    }

    public string[,] RenderPath(IReadOnlyCollection<Position> path)
    {
        var rendered = (string[,])_cells.Clone();

        foreach (var position in path)
        {
            if (rendered[position.Row, position.Column] is not ("F" or "S1" or "S2" or "S3"))
            {
                rendered[position.Row, position.Column] = "*";
            }
        }

        return rendered;
    }

    public static string FormatCells(string[,] cells)
    {
        var rows = cells.GetLength(0);
        var columns = cells.GetLength(1);
        var lines = new List<string>(rows);

        for (var row = 0; row < rows; row++)
        {
            var values = new string[columns];
            for (var column = 0; column < columns; column++)
            {
                values[column] = cells[row, column];
            }

            lines.Add(string.Join("  ", values));
        }

        return string.Join(Environment.NewLine, lines);
    }

    private static CosmicMap FromTokens(string[][] mapLines, int rows, int columns)
    {
        var cells = new string[rows, columns];
        var astronauts = new List<Astronaut>();
        Position? spaceStation = null;

        for (var row = 0; row < rows; row++)
        {
            for (var column = 0; column < columns; column++)
            {
                var symbol = Normalize(mapLines[row][column]);
                var position = new Position(row, column);
                cells[row, column] = symbol;

                if (symbol == "F")
                {
                    if (spaceStation is not null)
                    {
                        throw new FormatException("The map must contain exactly one Space Station (F).");
                    }

                    spaceStation = position;
                }
                else if (symbol is "S1" or "S2" or "S3")
                {
                    astronauts.Add(new Astronaut(symbol, position));
                }
            }
        }

        if (spaceStation is null)
        {
            throw new FormatException("The map must contain the Space Station (F).");
        }

        if (astronauts.Count is < 1 or > 3 || astronauts.All(astronaut => astronaut.Id != "S1"))
        {
            throw new FormatException("The map must contain S1 and may contain up to S2 and S3.");
        }

        if (astronauts.Select(astronaut => astronaut.Id).Distinct().Count() != astronauts.Count)
        {
            throw new FormatException("Each astronaut can appear only once.");
        }

        return new CosmicMap(
            cells,
            spaceStation.Value,
            astronauts.OrderBy(astronaut => astronaut.Id, StringComparer.Ordinal).ToList());
    }

    private static int FindNextIntegerLine(IReadOnlyList<string> input, int startIndex)
    {
        for (var i = startIndex; i < input.Count; i++)
        {
            if (IntegerRegex.IsMatch(input[i]))
            {
                return i;
            }
        }

        throw new FormatException("Could not find the map dimensions.");
    }

    private static int FirstInteger(string line)
    {
        var match = IntegerRegex.Match(line);
        if (!match.Success)
        {
            throw new FormatException("Expected a numeric map dimension.");
        }

        return int.Parse(match.Value);
    }

    private static string Normalize(string symbol)
    {
        var normalized = symbol.Trim().ToUpperInvariant();
        return normalized switch
        {
            "S1" or "S2" or "S3" or "F" or "O" or "0" or "X" or "D" => normalized,
            _ => throw new FormatException($"Unsupported cosmic symbol '{symbol}'.")
        };
    }
}

internal sealed record Astronaut(string Id, Position Position);

internal readonly record struct Position(int Row, int Column)
{
    public static Position operator +(Position left, Position right)
    {
        return new Position(left.Row + right.Row, left.Column + right.Column);
    }
}

internal sealed record MissionResult(
    Astronaut Astronaut,
    int? Distance,
    IReadOnlyList<Position> Path)
{
    public bool IsSuccess => Distance.HasValue;

    public static MissionResult Success(Astronaut astronaut, int distance, IReadOnlyList<Position> path)
    {
        return new MissionResult(astronaut, distance, path);
    }

    public static MissionResult Failure(Astronaut astronaut)
    {
        return new MissionResult(astronaut, null, Array.Empty<Position>());
    }

    public string Format(CosmicMap map)
    {
        if (!IsSuccess)
        {
            return $"Mission failed - Astronaut {Astronaut.Id} lost in space!";
        }

        var moveCount = Math.Max(0, Path.Count - 1);
        var hasWeightedCells = Path.Skip(1).Any(position => map.MovementCost(position) > 1);
        var summary = hasWeightedCells && Distance != moveCount
            ? $"Astronaut {Astronaut.Id} - Shortest path cost: {Distance} ({moveCount} moves)"
            : $"Astronaut {Astronaut.Id} - Shortest path: {Distance} steps";

        return string.Join(
            Environment.NewLine,
            summary,
            CosmicMap.FormatCells(map.RenderPath(Path)));
    }
}
