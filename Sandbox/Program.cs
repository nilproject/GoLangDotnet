using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading.Channels;
using System.Threading.Tasks;
using GoLang.StandardLibrary;

namespace Sandbox
{
    internal static class Program
    {
        public static void Test()
        {
            var func = (string s0, string s1) => Console.WriteLine(s0 + " " + s1);
            InternalFunctions.GoOperator(Tuple.Create(func.Target, "hello", "world"), func.Method.MetadataToken);
            Thread.Sleep(-1);
        }
        public static void Test2()
        {
            var t = TimeSpan.FromSeconds(1) * 10;

            Channel<int> channel = Channel.CreateUnbounded<int>(new UnboundedChannelOptions
            {

            });
        }

        public static void Test3()
        {
            var a = new int[10];
            a.GetEnumerator();

            var task = new TaskCompletionSource<int>();
            new ValueTask<int>(task.Task);
        }

        static void Main(string[] args)
        {
            //Test();
            //Test2();
            //Test3(); return;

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

#if false
                var channel = Channel.CreateUnbounded<int>();
                var type = newAssembly.GetTypes().First(x => x.Name.Contains("async"));
                var instance = Activator.CreateInstance(type);
                type.GetField("<var>c")!.SetValue(instance, channel.Reader);
                type.GetMethod("Invoke")!.Invoke(instance, null);

                for (var i = 0; i < 10; i++)
                {
                    Thread.Sleep(1000);
                    channel.Writer.TryWrite(i);
                }
#else
                //mainType.GetMethod("main")!.Invoke(null, null);
                mainType.GetMethod("closingChannel")!.Invoke(null, null);

                Thread.Sleep(10000);
#endif
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                File.WriteAllBytes("output.dll", new ReadOnlySpan<byte>(memoryStream.GetBuffer(), 0, (int)memoryStream.Length));
            }
        }
    }
}
