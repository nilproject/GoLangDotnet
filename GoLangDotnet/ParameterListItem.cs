using System.Reflection;

namespace GoLangDotnet;

internal record struct ParameterListItem(string Name, TypeInfo Type, bool Rest);
