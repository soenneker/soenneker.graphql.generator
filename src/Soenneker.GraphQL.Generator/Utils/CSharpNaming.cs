using System.Text.RegularExpressions;

namespace Soenneker.GraphQL.Generator.Utils;

/// <summary>
/// Helpers for converting GraphQL names to valid C# identifiers and PascalCase.
/// </summary>
internal static class CSharpNaming
{
    private static readonly Regex _pascalCaseTokenRegex = new("[A-Z]+(?![a-z])|[A-Z]?[a-z]+|\\d+", RegexOptions.Compiled);
    private static readonly HashSet<string> _cSharpKeywords = new(StringComparer.Ordinal)
    {
        "abstract", "as", "base", "bool", "break", "byte", "case", "catch", "char", "checked",
        "class", "const", "continue", "decimal", "default", "delegate", "do", "double", "else",
        "enum", "event", "explicit", "extern", "false", "finally", "fixed", "float", "for",
        "foreach", "goto", "if", "implicit", "in", "int", "interface", "internal", "is", "lock",
        "long", "namespace", "new", "null", "object", "operator", "out", "override", "params",
        "private", "protected", "public", "readonly", "ref", "return", "sbyte", "sealed",
        "short", "sizeof", "stackalloc", "static", "string", "struct", "switch", "this", "throw",
        "true", "try", "typeof", "uint", "ulong", "unchecked", "unsafe", "ushort", "using",
        "virtual", "void", "volatile", "while"
    };

    public static string ToClrTypeName(string name)
    {
        string sanitized = SanitizeIdentifier(name);
        return ToPascalCase(sanitized);
    }

    public static string ToClrPropertyName(string name, string containingTypeName)
    {
        string sanitized = SanitizeIdentifier(name);
        string propertyName = ToPascalCase(sanitized);

        if (string.Equals(propertyName, containingTypeName, StringComparison.Ordinal))
            propertyName += "Value";

        return propertyName;
    }

    public static string ToClrEnumMemberName(string name)
    {
        return ToClrTypeName(name);
    }

    public static string SanitizeIdentifier(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "_";

        bool prefix = char.IsDigit(value[0]);
        if (!prefix)
        {
            int i = 0;
            while (i < value.Length && (char.IsLetterOrDigit(value[i]) || value[i] == '_'))
                i++;
            if (i == value.Length)
                return _cSharpKeywords.Contains(value) ? "@" + value : value;
        }

        // A sanitized identifier containing an underscore cannot be a C# keyword.
        return string.Create(value.Length + (prefix ? 1 : 0), value, static (destination, input) =>
        {
            int index = 0;
            if (destination.Length != input.Length)
                destination[index++] = '_';
            foreach (char c in input)
                destination[index++] = char.IsLetterOrDigit(c) ? c : '_';
        });
    }

    public static string ToPascalCase(string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        int offset = value[0] == '@' ? 1 : 0;
        ReadOnlySpan<char> core = value.AsSpan(offset);
        int separators = core.Count('_');
        if (separators == core.Length)
            return offset == 0 ? "_" : "@_";
        if (separators == 0 && char.ToUpperInvariant(core[0]) == core[0])
            return value;

        return string.Create(value.Length - separators, value, static (destination, input) =>
        {
            int written = 0;
            if (input[0] == '@')
                destination[written++] = '@';

            ReadOnlySpan<char> remaining = input.AsSpan(written);
            foreach (Range range in remaining.Split('_'))
            {
                ReadOnlySpan<char> part = remaining[range];
                if (part.IsEmpty)
                    continue;
                destination[written++] = char.ToUpperInvariant(part[0]);
                part[1..].CopyTo(destination[written..]);
                written += part.Length - 1;
            }
        });
    }

    public static bool IsReservedKeyword(string value) => _cSharpKeywords.Contains(value);

    /// <summary>
    /// Returns a C#-safe parameter/variable name (with @ prefix when the name is a reserved keyword).
    /// Use when emitting method parameters and variable initializers so names like "namespace" become "@namespace".
    /// </summary>
    public static string SafeParameterName(string camelCaseName)
    {
        if (string.IsNullOrEmpty(camelCaseName)) return camelCaseName;
        return _cSharpKeywords.Contains(camelCaseName) ? "@" + camelCaseName : camelCaseName;
    }

    public static string ToCamelCase(string value)
    {
        if (string.IsNullOrEmpty(value))
            return value;

        int offset = value[0] == '@' ? 1 : 0;
        if (offset == 0 && char.ToLowerInvariant(value[0]) == value[0])
            return value;

        return string.Create(value.Length - offset, value, static (destination, input) =>
        {
            ReadOnlySpan<char> core = input.AsSpan(input.Length - destination.Length);
            destination[0] = char.ToLowerInvariant(core[0]);
            core[1..].CopyTo(destination[1..]);
        });
    }

    public static string ToOperationMethodName(string fieldName, string operationKind)
    {
        string clr = ToClrTypeName(fieldName);

        if (operationKind.Equals("Query", StringComparison.Ordinal))
            return "Get" + clr;

        if (operationKind.Equals("Mutation", StringComparison.Ordinal))
            return clr;

        return clr;
    }

    public static string ToOperationDataTypeName(string fieldName, string operationKind)
    {
        string methodName = ToOperationMethodName(fieldName, operationKind);
        return methodName + "Data";
    }

    public static string ToOperationValueMethodName(string fieldName, string operationKind)
    {
        string methodName = ToOperationMethodName(fieldName, operationKind);
        return methodName + "Value";
    }

    /// <summary>
    /// Returns the request builder type name for an operation (e.g. GetUserRequestBuilder, CreateUserRequestBuilder).
    /// </summary>
    public static string ToOperationRequestBuilderName(string fieldName, string operationKind)
    {
        string clr = ToClrTypeName(fieldName);
        if (operationKind.Equals("Query", StringComparison.Ordinal))
            return "Get" + clr + "RequestBuilder";
        return clr + "RequestBuilder";
    }

    /// <summary>
    /// Returns the variables/request type name for an operation (e.g. GetUserVariables, CustomerMergeVariables).
    /// Uses "Variables" suffix to avoid clashing with schema types like CustomerMergeRequest.
    /// </summary>
    public static string ToOperationRequestName(string fieldName, string operationKind)
    {
        string clr = ToClrTypeName(fieldName);
        if (operationKind.Equals("Query", StringComparison.Ordinal))
            return "Get" + clr + "Variables";
        return clr + "Variables";
    }

    /// <summary>
    /// Returns the property name on GraphQlClient (e.g. GetUser, CreateUser).
    /// </summary>
    public static string ToOperationBuilderPropertyName(string fieldName, string operationKind)
    {
        string clr = ToClrTypeName(fieldName);
        if (operationKind.Equals("Query", StringComparison.Ordinal))
            return "Get" + clr;
        return clr;
    }

    public static string ToOperationGroupBuilderName(string resourceName) => resourceName + "Builder";

    public static IReadOnlyList<string> SplitPascalCaseTokens(string value)
    {
        var tokens = new List<string>();

        foreach (ValueMatch match in _pascalCaseTokenRegex.EnumerateMatches(value))
            tokens.Add(value.Substring(match.Index, match.Length));

        return tokens;
    }
}
