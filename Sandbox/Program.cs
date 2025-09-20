using System.Collections;
using System.Reflection;
using System.Threading.Tasks;
using GoLang.StandardLibrary;

namespace Sandbox
{
    internal static class Program
    {
        public static void Test()
        {
            object e = InternalFunctions.GetStringEnumerator("1234");
            try
            {
                while (((IEnumerator)e).MoveNext())
                {
                    var cur = ((IEnumerator<KeyValuePair<int, ushort>>)e).Current;
                    var i = cur.Key;
                    var c = cur.Value;
                    FormattedIo.Print(i, c);
                }
            }
            finally
            {
                ((IDisposable)e).Dispose();
            }
        }

        static void Main(string[] args)
        {
            //Test();
            //return;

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
                var mainType = newAssembly.GetType("main")!;

                //var test0 = mainType.GetMethod("getStringWithNum")!.Invoke(null, [new int[0]]);
                //var test1 = mainType.GetMethod("getStr")!.Invoke(null, [1, 2]);
                //var test2 = mainType.GetMethod("testIn")!.Invoke(null, [1, 2, 3]);
                //var test3 = mainType.GetMethod("tupleReturn")!.Invoke(null, []);
                File.WriteAllBytes("output.dll", new ReadOnlySpan<byte>(memoryStream.GetBuffer(), 0, (int)memoryStream.Length));
                mainType.GetMethod("main")!.Invoke(null, null);
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                File.WriteAllBytes("output.dll", new ReadOnlySpan<byte>(memoryStream.GetBuffer(), 0, (int)memoryStream.Length));
            }
        }
    }
}
