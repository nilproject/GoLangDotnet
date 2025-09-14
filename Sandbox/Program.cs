using System.Reflection;
using System.Threading.Tasks;
using GoLang.StandardLibrary;

namespace Sandbox
{
    internal static class Program
    {
        static public void Test3()
        {
            var dec = 10m;
            var i = (int)dec;

            dec = (decimal)Environment.TickCount;
        }

        static public async Task Test()
        {
            for (int i = 0; i < 10; i++)
            {
                Console.WriteLine(i);
                await Task.Delay(10);
                Console.WriteLine(i + " end");
            }

            Console.WriteLine("end");
        }

        static void Test2()
        {
            FormattedIo.Print("Hello, world", "\n");
        }

        static void Main(string[] args)
        {
            var parser = new GoLangDotnet.GoLangParser();
            var fileName = "golang.code.go";
            var fileAst = parser.Parse(File.ReadAllText(fileName));
            var builder = new GoLangDotnet.GoLangAssemblyBuilder(new AssemblyName("go.dll"));
            builder.Files.Add((fileName, fileAst));
            var assembly = builder.Build();

            var memoryStream = new MemoryStream();
            assembly.Assembly.Save(memoryStream);

            try
            {
                var newAssembly = Assembly.Load(memoryStream.GetBuffer());
                newAssembly.GetType("main")!.GetMethod("main")!.Invoke(null, null);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                File.WriteAllBytes("output.dll", new ReadOnlySpan<byte>(memoryStream.GetBuffer(), 0, (int)memoryStream.Length));
            }
        }
    }
}
