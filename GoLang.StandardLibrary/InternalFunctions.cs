using System.Collections;
using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;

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

    public struct IntEnumerator(int count) : IEnumerator<int>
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

    public static IEnumerator<int> GetIntEnumerator(int count) => Enumerable.Range(0, count).GetEnumerator();

    private static Func<ITuple, object> proxyMethod(Type argsTupleType, MethodInfo methodInfo)
    {
        if (argsTupleType.IsValueType)
            throw new NotSupportedException();

        Func<ITuple, object> method;
        var parameters = methodInfo.GetParameters();
        var args = argsTupleType.GetProperties();

        if (parameters.Length + (methodInfo.IsStatic ? 0 : 1) != args.Length)
            throw new InvalidOperationException("Incorrect number of argumetns");

        var body = new Expression[parameters.Length + 2];
        var variables = new ParameterExpression[parameters.Length + 1];
        var argsPrm = Expression.Variable(argsTupleType, "convertedArgs");
        variables[^1] = argsPrm;

        for (var i = 0; i < parameters.Length; i++)
        {
            var variable = Expression.Parameter(parameters[i].ParameterType, parameters[i].Name);
            variables[i] = variable;
            var prop = Expression.Property(argsPrm, args[methodInfo.IsStatic ? i : (i + 1)]);

            ref var line = ref body[i + 1];

            if (prop.Type != parameters[i].ParameterType)
                line = Expression.Convert(prop, parameters[i].ParameterType);
            else
                line = prop;

            line = Expression.Assign(variable, line);
        }

        if (methodInfo.IsStatic)
            body[^1] = Expression.Call(methodInfo, variables.Take(parameters.Length));
        else
        {
            var arg = Expression.Property(argsPrm, args[0]) as Expression;
            if (args[0].PropertyType != methodInfo.ReflectedType)
                arg = Expression.Convert(arg, methodInfo.ReflectedType!);
            body[^1] = Expression.Call(arg, methodInfo, variables.Take(parameters.Length));
        }

        var argsAsInterface = Expression.Parameter(typeof(ITuple), "args");

        body[0] = Expression.Assign(argsPrm, Expression.Convert(argsAsInterface, argsTupleType));

        var methodBody = (Expression)Expression.Block(variables, body);

        if (methodBody.Type.IsValueType)
        {
            if (methodBody.Type == typeof(void))
            {
                methodBody = Expression.Block(methodBody, Expression.Constant(null));
            }
            else
            {
                methodBody = Expression.Convert(methodBody, typeof(object));
            }
        }

        method = Expression.Lambda<Func<ITuple, object>>(methodBody, argsAsInterface).Compile();
        return method;
    }

    private static readonly ConcurrentDictionary<RuntimeMethodHandle, ConcurrentDictionary<Type, Func<ITuple, object>>> _methodsCache = [];

    public static void GoOperator(ITuple? args, int methodToken)
    {
        if (args is not null && args.GetType().IsValueType)
            throw new NotSupportedException("ValueType for args is not supported");

        var method = Assembly.GetCallingAssembly().Modules.First().ResolveMethod(methodToken) ?? throw new ArgumentException("Method not found", nameof(methodToken));

        Type argsType = args?.GetType() ?? typeof(void);
        if (!_methodsCache.TryGetValue(method.MethodHandle, out var funcData) || !funcData.TryGetValue(argsType, out var func))
        {
            var proxiedMethod = proxyMethod(argsType, (MethodInfo)method);
            if (funcData == null)
            {
                funcData = new();
                funcData = _methodsCache.GetOrAdd(method.MethodHandle, funcData);
            }

            func = funcData.GetOrAdd(argsType, proxiedMethod);
        }

        Task.Run(() => func(args));
    }
}
