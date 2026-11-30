/*
    Copyright 2016-2017 Travel Modelling Group, Department of Civil Engineering, University of Toronto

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

public abstract class AstNode
{
    /// <summary>
    /// The starting point of the node
    /// </summary>
    internal readonly int Start;

    protected AstNode(int start)
    {
        Start = start;
    }

    /// <summary>
    /// Evaluates using pooled intermediate storage. An owned matrix or vector result must
    /// be disposed by the caller; a result that directly references an input remains borrowed.
    /// </summary>
    public ComputationResult Evaluate(IModule[] dataSources)
    {
        using var context = new EvaluationContext();
        var result = Evaluate(dataSources, context);
        context.Detach(result);
        return result;
    }

    internal abstract ComputationResult Evaluate(IModule[] dataSources, EvaluationContext context);

    internal abstract bool OptimizeAst(
        ref Expression ex,
        [NotNullWhen(false)] ref string? error);
}

public class ComputationResult
{
    public bool IsOdResult => OdData is not null;

    public bool IsVectorResult => VectorData is not null;

    public bool Error => ErrorMessage is not null;

    public string? ErrorMessage { get; private set; }

    public bool Accumulator { get; private set; }

    public enum VectorDirection
    {
        Unassigned,
        Horizontal,
        Vertical
    }

    public VectorDirection Direction { get; private set; }

    public Matrix OdData { get; }

    public Vector VectorData { get; }

    public float LiteralValue { get; }

    public bool IsValue => !IsOdResult && !IsVectorResult && !Error;

    // TODO: Get these warnings fixes once we have the time to do so. For now, we will just suppress them.
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
    public ComputationResult(float value)
    {
        LiteralValue = value;
    }

    public ComputationResult(Matrix data, bool accumulator)
    {
        OdData = data;
        Accumulator = accumulator;
    }

    public ComputationResult(Vector data, bool accumulator, VectorDirection direction = VectorDirection.Unassigned)
    {
        VectorData = data;
        Accumulator = accumulator;
        Direction = direction;
    }

    public ComputationResult(ComputationResult res, VectorDirection direction)
    {
        OdData = res.OdData;
        LiteralValue = res.LiteralValue;
        VectorData = res.VectorData;
        Accumulator = res.Accumulator;
        Direction = direction;
    }

    public ComputationResult(string errorMessage)
    {
        ErrorMessage = errorMessage;
    }
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
}
