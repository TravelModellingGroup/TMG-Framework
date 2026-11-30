/*
    Copyright 2016 Travel Modelling Group, Department of Civil Engineering, University of Toronto

    This file is part of XTMF.

    XTMF is free software: you can redistribute it and/or modify
    it under the terms of the GNU General Public License as published by
    the Free Software Foundation, either version 3 of the License, or
    (at your option) any later version.

    XTMF is distributed in the hope that it will be useful,
    but WITHOUT ANY WARRANTY; without even the implied warranty of
    MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
    GNU General Public License for more details.

    You should have received a copy of the GNU General Public License
    along with XTMF.  If not, see <http://www.gnu.org/licenses/>.
*/

namespace TMG.Frameworks.Data.Processing.AST;

public sealed class Variable : Value
{
    public readonly string Name;

    public Variable(int start, string name) : base(start)
    {
        Name = name;
    }

    internal override ComputationResult Evaluate(IModule[] dataSources, EvaluationContext context)
    {
        var source = dataSources.FirstOrDefault(d => d.Name == Name);
        if (source == null)
        {
            return new ComputationResult("Unable to find a data source named '" + Name + "'!");
        }
        if (source is PreloadedVariable preloaded)
        {
            return preloaded.Evaluate(context);
        }
        if (source is IFunction<Matrix> odSource)
        {
            return new ComputationResult(odSource.Invoke(), false);
        }
        if (source is IFunction<Vector> vectorSource)
        {
            return new ComputationResult(vectorSource.Invoke(), false);
        }
        if (source is IFunction<float> valueSource)
        {
            return new ComputationResult(valueSource.Invoke());
        }
        if (source is IFunction<Categories> map)
        {
            return new ComputationResult(context.RentVector(map.Invoke()), true, ComputationResult.VectorDirection.Unassigned);
        }
        return new ComputationResult("The data source '" + Name + "' was not of a valid resource type!");
    }
}

internal sealed class PreloadedVariable : BaseModule
{
    private readonly object _value;

    public PreloadedVariable(string? name, object value)
    {
        Name = name;
        _value = value;
    }

    public ComputationResult Evaluate(EvaluationContext context)
    {
        return _value switch
        {
            Matrix matrix => new ComputationResult(matrix, false),
            Vector vector => new ComputationResult(vector, false),
            float scalar => new ComputationResult(scalar),
            Categories categories => new ComputationResult(context.RentVector(categories), true, ComputationResult.VectorDirection.Unassigned),
            _ => throw new InvalidOperationException($"Unsupported preloaded variable type {_value.GetType().FullName}.")
        };
    }
}
