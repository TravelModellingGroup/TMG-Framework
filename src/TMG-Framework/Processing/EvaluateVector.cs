/*
    Copyright 2017 University of Toronto

    This file is part of TMG-Framework for XTMF2.

    TMG-Framework for XTMF2 is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.

    TMG-Framework for XTMF2 is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with TMG-Framework for XTMF2.  If not, see <http://www.gnu.org/licenses/>.
*/

using TMG.Frameworks.Data.Processing.AST;

namespace TMG.Processing;

[Module(Name = "Evaluate Vector", Description = "Evaluate a vector given the expression.",
    DocumentationLink = "http://tmg.utoronto.ca/doc/2.0")]
public class EvaluateVector : BaseFunction<Vector>
{
    [Parameter(Name = "Expression", Index = 0, Description = "The expression to compute using the following variables.")]
    public IFunction<string> Expression = null!;

    [SubModule(Name = "Variables", Description = "The variables to use in our expression", Index = 1)]
    public IModule[] Variables = null!;

    private readonly ExpressionCache _expressionCache = new();

    /// <summary>
    /// Computed results own pooled storage and must be disposed by the caller.
    /// Expressions returning an input directly leave that input borrowed.
    /// </summary>
    public override Vector Invoke()
    {
        string? error = null;
        // compile and optimize the expression
        if (!_expressionCache.TryGet(Expression.Invoke(), out var expression, ref error))
        {
            throw new XTMFRuntimeException(this, error);
        }
        using var context = new EvaluationContext();
        var result = expression.Evaluate(Variables, context);
        if (result.Error)
        {
            throw new XTMFRuntimeException(this, result.ErrorMessage);
        }
        // this easy case, the expression was of the correct type
        if (result.IsVectorResult)
        {
            context.Detach(result);
            return result.VectorData;
        }
        if (result.IsOdResult)
        {
            throw new XTMFRuntimeException(this, "The expression resulted in a matrix instead of a vector!");
        }
        throw new XTMFRuntimeException(this, "The expression resulted in a scalar instead of a vector!");
    }

    public override bool RuntimeValidation(ref string? error)
    {
        foreach (var module in Variables)
        {
            if (!(module is IFunction<Matrix> || module is IFunction<Vector> || module is IFunction<float>
                || module is IFunction<Categories>))
            {
                error = $"Invalid variable module type {module.GetType().Name} from module {module.Name}!";
                return false;
            }
        }
        return true;
    }
}
