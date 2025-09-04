
namespace GoLang.StandardLibrary;

[AttributeUsage(AttributeTargets.All, AllowMultiple = false, Inherited = false)]
public class GoLangAliasAttribute(string Alias) : Attribute
{
    public string Alias { get; } = Alias;
}

[AttributeUsage(AttributeTargets.Class, AllowMultiple = false, Inherited = false)]
public class GoLangPackageAttribute(string Name) : Attribute
{
    public string Name { get; } = Name;
}