namespace Sandbox
{
    internal class Program
    {
        static void Main(string[] args)
        {
            var parser = new GoLangDotnet.GoLangParser();
            var ast = parser.Parse(File.ReadAllText("golang.code.go"));
        }
    }
}
