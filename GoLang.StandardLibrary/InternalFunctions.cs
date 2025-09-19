using System.Collections;

namespace GoLang.StandardLibrary;

public class InternalFunctions
{
    public struct StringEnumerator(string str) : IEnumerator<KeyValuePair<int, ushort>>
    {
        private int i = -1;
        public KeyValuePair<int, ushort> Current => new(i, str[i]);

        object IEnumerator.Current => Current;

        public void Dispose() { }

        public bool MoveNext()
        {
            if (i + 1 < str.Length)
            {
                i++;
                return true;
            }

            return false;
        }

        public void Reset() => i = -1;
    }

    public static StringEnumerator GetStringEnumerator(string str) => new(str);

    public sealed class IntEnumerator(int count) : IEnumerator<int>
    {
        private int i = -1;
        public int Current => i;

        object IEnumerator.Current => Current;

        public void Dispose() { }

        public bool MoveNext()
        {
            if (i + 1 < count)
            {
                i++;
                return true;
            }

            return false;
        }

        public void Reset() => i = -1;
    }

    public static IntEnumerator GetIntEnumerator(int count) => new IntEnumerator(count);
}
