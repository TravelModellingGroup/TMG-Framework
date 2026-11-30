namespace TMG.Frameworks.Data.Processing.AST;

internal sealed class ExpressionCache
{
    private readonly object _sync = new();
    private string? _text;
    private Expression? _expression;

    internal bool TryGet(string text, [NotNullWhen(true)] out Expression? expression,
        [NotNullWhen(false)] ref string? error)
    {
        lock (_sync)
        {
            if (_expression is not null && text == _text)
            {
                expression = _expression;
                return true;
            }
            if (!Compiler.Compile(text, out expression, ref error))
            {
                return false;
            }
            _text = text;
            _expression = expression;
            return true;
        }
    }
}
