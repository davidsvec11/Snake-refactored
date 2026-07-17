using System;
using System.Collections.Generic;

namespace Snake;

public readonly record struct Position(int X, int Y)
{
    public Position Add(Position offset) => new(X + offset.X, Y + offset.Y);
}

public enum Direction
{
    Up,
    Down,
    Left,
    Right
}

public static class DirectionExtensions
{
    public static Position ToOffset(this Direction direction) => direction switch
    {
        Direction.Up => new Position(0, -1),
        Direction.Down => new Position(0, 1),
        Direction.Left => new Position(-1, 0),
        Direction.Right => new Position(1, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(direction))
    };

    public static Direction Opposite(this Direction direction) => direction switch
    {
        Direction.Up => Direction.Down,
        Direction.Down => Direction.Up,
        Direction.Left => Direction.Right,
        Direction.Right => Direction.Left,
        _ => throw new ArgumentOutOfRangeException(nameof(direction))
    };
}

public interface IRandomProvider
{
    int Next(int minInclusive, int maxExclusive);
}

public sealed class SystemRandomProvider : IRandomProvider
{
    private readonly Random _random = new();

    public int Next(int minInclusive, int maxExclusive) => _random.Next(minInclusive, maxExclusive);
}

public sealed class Board
{
    private const int MinimumSize = 5;

    public int Width { get; }
    public int Height { get; }

    public Board(int width, int height)
    {
        if (width < MinimumSize || height < MinimumSize)
        {
            throw new ArgumentOutOfRangeException(nameof(width), "Hracia plocha je príliš malá.");
        }

        Width = width;
        Height = height;
    }

    public bool IsWall(Position position) =>
        position.X <= 0 || position.X >= Width - 1 ||
        position.Y <= 0 || position.Y >= Height - 1;

    public Position RandomInteriorPosition(IRandomProvider random) =>
        new(random.Next(1, Width - 1), random.Next(1, Height - 1));
}

public sealed class SnakeBody
{
    private readonly LinkedList<Position> _segments = new();

    public SnakeBody(Position startingHead)
    {
        _segments.AddLast(startingHead);
    }

    public Position Head => _segments.Last!.Value;

    public IReadOnlyCollection<Position> Segments => _segments;

    public int Length => _segments.Count;

    public bool Occupies(Position position) => _segments.Contains(position);

    public void Grow(Position newHead) => _segments.AddLast(newHead);

    public void RemoveTail() => _segments.RemoveFirst();
}

public sealed class GameEngine
{
    private const int InitialSnakeLength = 5;

    private readonly IRandomProvider _random;
    private Direction _direction = Direction.Right;

    public Board Board { get; }
    public SnakeBody Snake { get; }
    public Position Berry { get; private set; }
    public int Score { get; private set; } = InitialSnakeLength;
    public bool IsGameOver { get; private set; }

    public GameEngine(Board board, IRandomProvider random)
    {
        Board = board;
        _random = random;
        Snake = new SnakeBody(new Position(board.Width / 2, board.Height / 2));
        Berry = Board.RandomInteriorPosition(_random);
    }

    public void ChangeDirection(Direction newDirection)
    {
        if (newDirection != _direction.Opposite())
        {
            _direction = newDirection;
        }
    }

    public void Tick()
    {
        if (IsGameOver)
        {
            return;
        }

        var newHead = Snake.Head.Add(_direction.ToOffset());

        if (Board.IsWall(newHead) || Snake.Occupies(newHead))
        {
            IsGameOver = true;
            return;
        }

        Snake.Grow(newHead);
        HandlePossibleBerry(newHead);
    }

    private void HandlePossibleBerry(Position newHead)
    {
        if (newHead == Berry)
        {
            Score++;
            Berry = Board.RandomInteriorPosition(_random);
            return;
        }

        if (Snake.Length > Score)
        {
            Snake.RemoveTail();
        }
    }
}


public interface IRenderer
{
    void Render(GameEngine engine);

    void RenderGameOver(int score);
}

public sealed class ConsoleRenderer : IRenderer
{
    private const char WallSymbol = '■';
    private const char SnakeSymbol = '■';
    private const char BerrySymbol = '■';

    public void Render(GameEngine engine)
    {
        Console.Clear();
        DrawWalls(engine.Board);
        DrawSnake(engine.Snake);
        DrawBerry(engine.Berry);
    }

    public void RenderGameOver(int score)
    {
        Console.ForegroundColor = ConsoleColor.White;
        Console.WriteLine($"Koniec hry. Skóre: {score}");
    }

    private static void DrawWalls(Board board)
    {
        Console.ForegroundColor = ConsoleColor.White;

        for (int x = 0; x < board.Width; x++)
        {
            DrawAt(x, 0, WallSymbol);
            DrawAt(x, board.Height - 1, WallSymbol);
        }

        for (int y = 0; y < board.Height; y++)
        {
            DrawAt(0, y, WallSymbol);
            DrawAt(board.Width - 1, y, WallSymbol);
        }
    }

    private static void DrawSnake(SnakeBody snake)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        foreach (var segment in snake.Segments)
        {
            DrawAt(segment.X, segment.Y, SnakeSymbol);
        }

        Console.ForegroundColor = ConsoleColor.Red;
        DrawAt(snake.Head.X, snake.Head.Y, SnakeSymbol);
    }

    private static void DrawBerry(Position berry)
    {
        Console.ForegroundColor = ConsoleColor.Cyan;
        DrawAt(berry.X, berry.Y, BerrySymbol);
    }

    private static void DrawAt(int x, int y, char symbol)
    {
        Console.SetCursorPosition(x, y);
        Console.Write(symbol);
    }
}

public interface IInputProvider
{
    Direction? WaitForDirection(TimeSpan timeout);
}

public sealed class ConsoleInputProvider : IInputProvider
{
    public Direction? WaitForDirection(TimeSpan timeout)
    {
        var deadline = DateTime.Now.Add(timeout);
        Direction? pressedDirection = null;

        while (DateTime.Now < deadline)
        {
            if (!Console.KeyAvailable)
            {
                continue;
            }

            var key = Console.ReadKey(intercept: true).Key;
            pressedDirection ??= ToDirection(key);
        }

        return pressedDirection;
    }

    private static Direction? ToDirection(ConsoleKey key) => key switch
    {
        ConsoleKey.UpArrow => Direction.Up,
        ConsoleKey.DownArrow => Direction.Down,
        ConsoleKey.LeftArrow => Direction.Left,
        ConsoleKey.RightArrow => Direction.Right,
        _ => null
    };
}

internal static class Program
{
    private static readonly TimeSpan TickDuration = TimeSpan.FromMilliseconds(500);

    private static void Main()
    {
        Console.WindowHeight = 16;
        Console.WindowWidth = 32;
        Console.CursorVisible = false;

        var board = new Board(Console.WindowWidth, Console.WindowHeight);
        var engine = new GameEngine(board, new SystemRandomProvider());
        IRenderer renderer = new ConsoleRenderer();
        IInputProvider input = new ConsoleInputProvider();

        RunGameLoop(engine, renderer, input);

        renderer.RenderGameOver(engine.Score);
    }

    private static void RunGameLoop(GameEngine engine, IRenderer renderer, IInputProvider input)
    {
        while (!engine.IsGameOver)
        {
            renderer.Render(engine);

            var direction = input.WaitForDirection(TickDuration);
            if (direction is not null)
            {
                engine.ChangeDirection(direction.Value);
            }

            engine.Tick();
        }
    }
}
