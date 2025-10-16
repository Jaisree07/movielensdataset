using System;

namespace MovieLensApp.View
{
    public static class ConsoleView
    {
        public static bool AskUseMultithreading()
        {
            Console.Write("Use multithreading? (y/n): ");
            var s = Console.ReadLine()?.Trim().ToLower() ?? "n";
            return s == "y";
        }
    }
}
