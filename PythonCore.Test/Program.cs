using Newtonsoft.Json;

namespace PythonCore.Test
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            try
            {
                Console.WindowWidth = 180;
                Console.WindowHeight = 50;
                Console.SetWindowPosition(0, 0);

                PyEngine.Initialize();
                PyEngine.PyPrint("666");

                using (PyEngine.GIL())
                {
                    var result = PyEngine.Exec("1+1");
                    Console.WriteLine(result);
                }

            }
            catch (Exception ex)
            {
                Console.WriteLine($"{ex}");
            }
        }
    }
}
