using ChessBot.Core;
using System;
using System.IO;

namespace ChessBot;

public class EngineInterface
{
    readonly Client player;

    static readonly string[] positionLabels = new[] { "position", "fen", "moves" };

    static readonly string[] goLabels = new[]
        { "go", "movetime", "wtime", "btime", "winc", "binc", "movestogo", "perft" };

    public EngineInterface()
    {
        player = new Client();
        player.OnMoveChosen += OnMoveChosen;
    }

    public void ListenCommand(string msg)
    {
        msg = msg.Trim();
        string msgType = msg.Split(' ')[0].ToLower();

        switch (msgType)
        {
            case "uci":
                Respond("id name ChessBot");
                Respond("id author LockDownAmmo");
                Respond("uciok");
                break;
            case "isready":
                Respond("readyok");
                break;
            case "ucinewgame":
                player.NewGame();
                break;
            case "position":
                ProcessPositionCommand(msg);
                break;
            case "go":
                ProcessGoCommand(msg);
                break;
            case "stop":
                if (player.IsThinking)
                {
                    player.StopThinking();
                }

                break;
            case "quit":
                player.Quit();
                break;
        }
    }

    void OnMoveChosen(string move)
    {
        Respond("bestmove " + move);
    }

    void ProcessGoCommand(string msg)
    {
        if (msg.Contains("movetime"))
        {
            int moveTimeMs = TryGetLabelledValueInt(msg, "movetime", goLabels);
            player.ThinkTimed(moveTimeMs);
        }

        if (msg.Contains("perft"))
        {
            int depth = TryGetLabelledValueInt(msg, "perft", goLabels);
            long nodes = player.PerftDivisions(depth, false, (move, nodes) => { Respond($"{move}: {nodes}"); });
            Respond("");
            Respond($"Nodes Searched: {nodes}");
        }
    }

    void ProcessPositionCommand(string msg)
    {
        string customFen;
        if (msg.ToLower().Contains("startpos"))
        {
            customFen = FENHelper.StartingPos;
        }
        else if (msg.ToLower().Contains("fen"))
        {
            customFen = TryGetLabelledValue(msg, "fen", positionLabels);
        }
        else
        {
            Respond("error Invalid position command (expected 'startpos' or 'fen')");
            return;
        }

        string allMoves = TryGetLabelledValue(msg, "moves", positionLabels);

        if (customFen == player.board.initialFEN)
        {
            List<string> playerMoveHistory = player.board.HistoryMoveUCI;
            if (!string.IsNullOrEmpty(allMoves))
            {
                string[] moveList = allMoves.Split(' ');
                if (moveList.Length > playerMoveHistory.Count)
                {
                    int pointer = 0;
                    while (pointer != playerMoveHistory.Count && playerMoveHistory[pointer] == moveList[pointer])
                    {
                        pointer++;
                    }

                    if (pointer == playerMoveHistory.Count)
                    {
                        for (; pointer < moveList.Length; pointer++)
                        {
                            player.MakeMove(moveList[pointer]);
                        }

                        player.board.HistoryMoveUCI = new List<string>(moveList);
                        return;
                    }
                }
                else
                {
                    int pointer = 0;
                    while (pointer != moveList.Length && playerMoveHistory[pointer] == moveList[pointer])
                    {
                        pointer++;
                    }

                    if (pointer == moveList.Length)
                    {
                        for (pointer = playerMoveHistory.Count; pointer >= moveList.Length; pointer--)
                        {
                            player.UnmakeMove(playerMoveHistory[pointer]);
                        }
                        player.board.HistoryMoveUCI = new List<string>(moveList);
                        return;
                    }
                }
            }
            else if (playerMoveHistory.Count == 0)
            {
                return;
            }
        }

        player.SetPosition(customFen);
        if (!string.IsNullOrEmpty(allMoves))
        {
            string[] moveList = allMoves.Split(' ');
            player.board.HistoryMoveUCI = new List<string>(moveList);
            foreach (string move in moveList)
            {
                player.MakeMove(move);
            }
        }
    }

    void Respond(string reponse)
    {
        Console.WriteLine(reponse);
    }

    static int TryGetLabelledValueInt(string text, string label, string[] allLabels, int defaultValue = 0)
    {
        string valueString = TryGetLabelledValue(text, label, allLabels, defaultValue + "");
        if (int.TryParse(valueString.Split(' ')[0], out int result))
        {
            return result;
        }

        return defaultValue;
    }

    static string TryGetLabelledValue(string text, string label, string[] allLabels, string defaultValue = "")
    {
        text = text.Trim();
        if (text.Contains(label))
        {
            int valueStart = text.IndexOf(label) + label.Length;
            int valueEnd = text.Length;
            foreach (string otherID in allLabels)
            {
                if (otherID != label && text.Contains(otherID))
                {
                    int otherIDStartIndex = text.IndexOf(otherID);
                    if (otherIDStartIndex > valueStart && otherIDStartIndex < valueEnd)
                    {
                        valueEnd = otherIDStartIndex;
                    }
                }
            }

            return text.Substring(valueStart, valueEnd - valueStart).Trim();
        }

        return defaultValue;
    }
}