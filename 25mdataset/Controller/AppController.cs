using System;
using MovieLensApp.Model;
using MovieLensApp.View;

namespace MovieLensApp.Controller
{
    public class AppController
    {
        private readonly MovieLensData _data;
        private readonly ReportGenerator _generator;

        public AppController()
        {
            _data = new MovieLensData();
            Console.WriteLine("Loading data from Data/ ...");
            _data.LoadData();
            _generator = new ReportGenerator(_data);
        }

        public void Run()
        {
            bool useThreads = ConsoleView.AskUseMultithreading();

            Console.WriteLine();
            Console.WriteLine(useThreads ? "Running WITH multithreading..." : "Running WITHOUT multithreading...");
            _generator.GenerateAllReports(useThreads);

            Console.WriteLine();
            Console.WriteLine("Done. Check the Output folder.");
        }
    }
}
