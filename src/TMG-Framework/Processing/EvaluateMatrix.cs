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

[Module(Name = "Evaluate Matrix", Description = "Evaluates a matrix given the expression.",
    DocumentationLink = "http://tmg.utoronto.ca/doc/2.0")]
public class EvaluateMatrix : BaseFunction<Matrix>
{
    [Parameter(Name = "Expression", Index = 0, Description = "The expression to compute using the following variables.")]
    public IFunction<string> Expression = null!;

    [SubModule(Name = "Variables", Description = "The variables to use in our expression", Index = 1)]
    public IModule[] Variables = null!;

    private string? PreviousExpressionString = null;
    private Expression? PreviousExpression = null;

    private IModule[] LoadVariables()
    {
        var matrices = new List<(int Index, IFunction<Matrix> Source)>();
        var vectors = new List<(int Index, IFunction<Vector> Source)>();
        var scalars = new List<(int Index, IFunction<float> Source)>();
        var categories = new List<(int Index, IFunction<Categories> Source)>();
        var preloaded = new IModule[Variables.Length];

        for (int i = 0; i < Variables.Length; i++)
        {
            var source = Variables[i];
            if (source is IFunction<Matrix> matrix)
            {
                matrices.Add((i, matrix));
            }
            else if (source is IFunction<Vector> vector)
            {
                vectors.Add((i, vector));
            }
            else if (source is IFunction<float> scalar)
            {
                scalars.Add((i, scalar));
            }
            else if (source is IFunction<Categories> categorySource)
            {
                categories.Add((i, categorySource));
            }
            else
            {
                preloaded[i] = source;
            }
        }

        var totalSources = matrices.Count + vectors.Count + scalars.Count + categories.Count;
        Parallel.For(0, totalSources, i =>
        {
            if (i < matrices.Count)
            {
                var (index, source) = matrices[i];
                preloaded[index] = new PreloadedVariable(source.Name, source.Invoke());
            }
            else
            {
                var sourceIndex = i - matrices.Count;
                if (sourceIndex < vectors.Count)
                {
                    var (index, source) = vectors[sourceIndex];
                    preloaded[index] = new PreloadedVariable(source.Name, source.Invoke());
                }
                else if ((sourceIndex -= vectors.Count) < scalars.Count)
                {
                    var (index, source) = scalars[sourceIndex];
                    preloaded[index] = new PreloadedVariable(source.Name, source.Invoke());
                }
                else
                {
                    sourceIndex -= scalars.Count;
                    var (index, source) = categories[sourceIndex];
                    preloaded[index] = new PreloadedVariable(source.Name, source.Invoke());
                }
            }
        });
        return preloaded;
    }

    public override Matrix Invoke()
    {
        string? error = null;
        // compile and optimize the expression
        var expressionString = Expression.Invoke();
        if (PreviousExpression == null || expressionString != PreviousExpressionString)
        {
            PreviousExpressionString = expressionString;
            if (!TMG.Frameworks.Data.Processing.AST.Compiler.Compile(expressionString, out var expression, ref error))
            {
                throw new XTMFRuntimeException(this, error);
            }
            PreviousExpression = expression;
        }
        var result = PreviousExpression.Evaluate(LoadVariables());
        if (result.Error)
        {
            throw new XTMFRuntimeException(this, result.ErrorMessage);
        }
        // this easy case, the expression was of the correct type
        if (result.IsOdResult)
        {
            return result.OdData;
        }
        // if the result ended up being a
        if (result.IsVectorResult)
        {
            throw new XTMFRuntimeException(this, "The expression resulted in a vector instead of a matrix!");
        }
        throw new XTMFRuntimeException(this, "The expression resulted in a scalar instead of a matrix!");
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
