namespace ChessBot;
using System;

public static class Program
{
    public static void Main(string[] args)
    {
        EngineInterface engine = new();

        string cmd = String.Empty;
        while (cmd != "quit")
        {
            cmd = Console.ReadLine();
            engine.ListenCommand(cmd);
        }

    }

}