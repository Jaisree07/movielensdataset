using System;
using MovieLensApp.Controller;

namespace MovieLensApp
{
    class Program
    {
        static void Main(string[] args)
        {
            try
            {
                var controller = new AppController();
                controller.Run();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Unhandled exception: " + ex);
            }

            Console.WriteLine("Press Enter to exit...");
            Console.ReadLine();
        }
    }
}
