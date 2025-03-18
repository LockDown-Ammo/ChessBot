using ChessBot.Core;
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using static System.Math;
using System.Linq;

namespace ChessBot;

public class Client
{
    public event Action<string>? OnMoveChosen;
    public bool IsThinking { get; private set; }

    private readonly Searcher searcher;
    public readonly Board board;
    private readonly MoveGenerator moveGen;
    readonly AutoResetEvent searchWaitHandle;
    CancellationTokenSource? cancelSearchTimer;

    int currentSearchID;
    bool isQuitting;

    public Client()
    {
        board = new Board();
        board.LoadStartPosition();
        moveGen = new MoveGenerator();
        searcher = new Searcher(board);
        searcher.OnSearchComplete += OnSearchComplete;
        searchWaitHandle = new AutoResetEvent(false);
        Task.Factory.StartNew(SearchThread, TaskCreationOptions.LongRunning);
    }

    public void NewGame()
    {
        searcher.ResetForNewPosition();
    }

    public void SetPosition(string fen)
    {
        board.LoadPosition(fen);
    }

    public void MakeMove(string moveString)
    {
        Move move = MoveHelper.GetMoveFromUCIName(moveString, board);
        board.MakeMove(move);
    }
    public void UnmakeMove(string moveString)
    {
        Move move = MoveHelper.GetMoveFromUCIName(moveString, board);
        board.UnmakeMove(move);
    }

    void StartSearch(int timeMs)
    {
        currentSearchID++;
        searchWaitHandle.Set();
        cancelSearchTimer = new CancellationTokenSource();
        Task.Delay(timeMs, cancelSearchTimer.Token).ContinueWith((task) => EndSearch(currentSearchID));
    }

    void SearchThread()
    {
        while (!isQuitting)
        {
            searchWaitHandle.WaitOne();
            searcher.StartSearch();
        }
    }

    public void ThinkTimed(int timeMs)
    {
        IsThinking = true;
        cancelSearchTimer?.Cancel();
        StartSearch(timeMs);
    }

    public void StopThinking()
    {
        EndSearch();
    }

    public void Quit()
    {
        isQuitting = true;
        EndSearch();
    }

    void EndSearch()
    {
        cancelSearchTimer?.Cancel();
        if (IsThinking)
        {
            searcher.EndSearch();
        }
    }

    void EndSearch(int searchID)
    {
        if (cancelSearchTimer != null && cancelSearchTimer.IsCancellationRequested)
        {
            return;
        }

        if (currentSearchID == searchID)
        {
            EndSearch();
        }
    }

    void OnSearchComplete(Move move)
    {
        IsThinking = false;
        string moveName = MoveHelper.GetUCINameFromMove(move).Replace("=", "");
        OnMoveChosen?.Invoke(moveName);
    }

    public long PerftDivisions(int depth, bool parallel, Action<string, long> onDivisionCompleted)
    {
        if (parallel) return ParallelPerftDivisions(board, depth, onDivisionCompleted);
        return PerftDivisionsRecursive(board, depth, onDivisionCompleted);
    }

    private long PerftRecursive(Board board, int depth)
    {
        if (depth == 0)
        {
            return 1;
        }
        if (depth == 1)
            return moveGen.GenerateMoves(board).Length;
    
        var moves = moveGen.GenerateMoves(board);
        long nodes = 0;
    
        foreach (var move in moves)
        {
            board.MakeMove(move);
            nodes += PerftRecursive(board, depth - 1);
            board.UnmakeMove(move);
        }
        return nodes;
    }
    
    long PerftDivisionsRecursive(Board board, int depth, Action<string, long> onDivisionCompleted)
    {
        var moves = moveGen.GenerateMoves(board);
        long totalNodes = 0;

        foreach (var move in moves)
        {
            board.MakeMove(move);
            long nodes = PerftRecursive(board, depth - 1);
            totalNodes += nodes;
            board.UnmakeMove(move);

            string moveName = MoveHelper.GetUCINameFromMove(move);
            onDivisionCompleted(moveName, nodes);
        }

        return totalNodes;
    }

    long ParallelPerftDivisions(Board board, int depth, Action<string, long> onDivisionCompleted)
    {
        if (depth < 2)
        {
            return PerftDivisionsRecursive(board, depth, onDivisionCompleted);
        }
        
        long totalNodes = 0;
        var moves = moveGen.GenerateMoves(board);
        Parallel.ForEach(moves.ToArray(), move =>
        {
            board.MakeMove(move);
            long nodes = PerftRecursive(board, depth - 1);
            totalNodes += nodes;
            board.UnmakeMove(move);

            string moveName = MoveHelper.GetUCINameFromMove(move);
            onDivisionCompleted(moveName, nodes);
        });
        return totalNodes;
    }

    public static string GetResourcePath(params string[] localPath)
    {
        return Path.Combine(Directory.GetCurrentDirectory(), "resources", Path.Combine(localPath));
    }

    public static string ReadResourceFile(string localPath)
    {
        return File.ReadAllText(GetResourcePath(localPath));
    }
}