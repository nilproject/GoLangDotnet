namespace GoLang.StandardLibrary;

[GoLangAlias("error")]
public interface IError
{
    string GetErrorText();
}

public class Error(string Content) : IError
{
    [GoLangAlias("Error")]
    public string GetErrorText() => Content;

    public static implicit operator Error(string Content) => new Error(Content);
}
