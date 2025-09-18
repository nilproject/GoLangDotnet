namespace GoLang.StandardLibrary;

public class InternalFunctions
{
    public static IEnumerator<(int i, char c)> GetStringEnumerator(string str)
    {
        for (int i = 0; i < str.Length; i++)
        {
            yield return (i, str[i]);
        }
    }
}
