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

using TMG.Utilities;

namespace TMG.Frameworks.Data.Processing.AST;

public sealed class FunctionCall : Value
{

    public enum FunctionType
    {
        Undefined,
        Transpose,
        SumRows,
        SumColumns,
        AsHorizontal,
        AsVertical,
        Sum,
        Abs,
        Avg,
        AvgRows,
        AvgColumns,
        E,
        Pi,
        Length,
        LengthColumns,
        LengthRows,
        ZeroMatrix,
        Matrix,
        IdentityMatrix,
        Log,
        Sqrt,
        If,
        IfNaN,
        Normalize,
        NormalizeColumns,
        NormalizeRows,
        Max,
        Min
    }

    private readonly FunctionType _type;

    private readonly Expression[] _parameters;

    private FunctionCall(int start, FunctionType call, Expression[] parameters) : base(start)
    {
        _parameters = parameters;
        _type = call;
    }

    internal override bool OptimizeAst(ref Expression ex,
        [NotNullWhen(false)] ref string? error)
    {
        for (int i = 0; i < _parameters.Length; i++)
        {
            if (!_parameters[i].OptimizeAst(ref _parameters[i], ref error))
            {
                return false;
            }
        }
        return true;
    }

    public static bool GetCall(int start, string call, Expression[] parameters,
        [NotNullWhen(true)] out FunctionCall? ex,
        [NotNullWhen(false)] ref string? error)
    {
        //decode the call to a type
        ex = null;
        if (!Decode(call, ref error, out FunctionType type))
        {
            return false;
        }
        ex = new FunctionCall(start, type, parameters);
        return true;
    }

    private static bool Decode(string call,
        [NotNullWhen(false)] ref string? error,
        out FunctionType type)
    {
        type = FunctionType.Undefined;
        call = call.ToLowerInvariant();
        switch (call)
        {
            case "ashorizontal":
                type = FunctionType.AsHorizontal;
                return true;
            case "asvertical":
                type = FunctionType.AsVertical;
                return true;
            case "transpose":
                type = FunctionType.Transpose;
                return true;
            case "sumrows":
                type = FunctionType.SumRows;
                return true;
            case "sumcolumns":
                type = FunctionType.SumColumns;
                return true;
            case "sum":
                type = FunctionType.Sum;
                return true;
            case "abs":
                type = FunctionType.Abs;
                return true;
            case "avg":
                type = FunctionType.Avg;
                return true;
            case "avgrows":
                type = FunctionType.AvgRows;
                return true;
            case "avgcolumns":
                type = FunctionType.AvgColumns;
                return true;
            case "e":
                type = FunctionType.E;
                return true;
            case "pi":
                type = FunctionType.Pi;
                return true;
            case "length":
                type = FunctionType.Length;
                return true;
            case "lengthrows":
                type = FunctionType.LengthRows;
                return true;
            case "lengthcolumns":
                type = FunctionType.LengthColumns;
                return true;
            case "zeromatrix":
                type = FunctionType.ZeroMatrix;
                return true;
            case "matrix":
                type = FunctionType.Matrix;
                return true;
            case "identitymatrix":
                type = FunctionType.IdentityMatrix;
                return true;
            case "log":
                type = FunctionType.Log;
                return true;
            case "sqrt":
                type = FunctionType.Sqrt;
                return true;
            case "if":
                type = FunctionType.If;
                return true;
            case "ifnan":
                type = FunctionType.IfNaN;
                return true;
            case "normalize":
                type = FunctionType.Normalize;
                return true;
            case "normalizecolumns":
                type = FunctionType.NormalizeColumns;
                return true;
            case "normalizerows":
                type = FunctionType.NormalizeRows;
                return true;
            case "max":
                type = FunctionType.Max;
                return true;
            case "min":
                type = FunctionType.Min;
                return true;
            default:
                error = "The function '" + call + "' is undefined!";
                return false;
        }
    }

    internal override ComputationResult Evaluate(IModule[] dataSources, EvaluationContext context)
    {
        var values = new ComputationResult[_parameters.Length];
        ComputationResult? result = null;
        try
        {
            return result = EvaluateFunction(dataSources, values, context);
        }
        finally
        {
            context.ReleaseOperands(result, values);
        }
    }

    private ComputationResult EvaluateFunction(IModule[] dataSources, ComputationResult[] values, EvaluationContext context)
    {
        // first evaluate the parameters
        switch (_parameters.Length)
        {
            case 0:
                break;
            case 1:
                {
                    values[0] = _parameters[0].Evaluate(dataSources, context);
                    if (values[0].Error)
                    {
                        return values[0];
                    }
                }
                break;
            default:
                {
                    System.Threading.Tasks.Parallel.For(0, values.Length, (int i) =>
                    {
                        values[i] = _parameters[i].Evaluate(dataSources, context);
                    });
                    for (int i = 0; i < values.Length; i++)
                    {
                        if (values[i].Error)
                        {
                            return values[i];
                        }
                    }
                }
                break;
        }

        switch (_type)
        {
            case FunctionType.AsHorizontal:
                if (values.Length != 1)
                {
                    return new ComputationResult("AsHorizontal at position " + Start + " was executed with the wrong number of parameters!");
                }
                if (!values[0].IsVectorResult)
                {
                    return new ComputationResult("AsHorizontal at position " + Start + " was executed with a parameter that was not a vector!");
                }
                return new ComputationResult(values[0], ComputationResult.VectorDirection.Horizontal);
            case FunctionType.AsVertical:
                if (values.Length != 1)
                {
                    return new ComputationResult("AsVertical at position " + Start + " was executed with the wrong number of parameters!");
                }
                if (!values[0].IsVectorResult)
                {
                    return new ComputationResult("AsVertical at position " + Start + " was executed with a parameter that was not a vector!");
                }
                return new ComputationResult(values[0], ComputationResult.VectorDirection.Vertical);
            case FunctionType.Transpose:
                {
                    if (values.Length != 1)
                    {
                        return new ComputationResult("Transpose at position " + Start + " was executed with the wrong number of parameters!");
                    }
                    if (values[0].IsVectorResult)
                    {
                        switch (values[0].Direction)
                        {
                            case ComputationResult.VectorDirection.Horizontal:
                                return new ComputationResult(values[0], ComputationResult.VectorDirection.Vertical);
                            case ComputationResult.VectorDirection.Vertical:
                                return new ComputationResult(values[0], ComputationResult.VectorDirection.Horizontal);
                            case ComputationResult.VectorDirection.Unassigned:
                                return new ComputationResult("Unable to transpose an vector that does not have a directionality!");
                        }
                    }
                    if (values[0].IsValue)
                    {
                        return new ComputationResult("The parameter to Transpose at position " + Start + " was executed against a scalar!");
                    }
                    if (values[0].IsOdResult)
                    {
                        return TransposeOd(values[0], context);
                    }
                    return new ComputationResult("Unsupported data type for Transpose at position " + Start + ".");
                }
            case FunctionType.SumRows:
                if (values.Length != 1)
                {
                    return new ComputationResult("SumRows was executed with the wrong number of parameters!");
                }
                if (!values[0].IsOdResult)
                {
                    return new ComputationResult("SumRows was executed with a parameter that was not a matrix!");
                }
                return SumRows(values[0], context);
            case FunctionType.SumColumns:
                if (values.Length != 1)
                {
                    return new ComputationResult("SumColumns was executed with the wrong number of parameters!");
                }
                if (!values[0].IsOdResult)
                {
                    return new ComputationResult("SumColumns was executed with a parameter that was not a matrix!");
                }
                return SumColumns(values[0], context);
            case FunctionType.AvgRows:
                if (values.Length != 1)
                {
                    return new ComputationResult("AvgRows was executed with the wrong number of parameters!");
                }
                if (!values[0].IsOdResult)
                {
                    return new ComputationResult("AvgRows was executed with a parameter that was not a matrix!");
                }
                return AvgRows(values[0], context);
            case FunctionType.AvgColumns:
                if (values.Length != 1)
                {
                    return new ComputationResult("AvgColumns was executed with the wrong number of parameters!");
                }
                if (!values[0].IsOdResult)
                {
                    return new ComputationResult("AvgColumns was executed with a parameter that was not a matrix!");
                }
                return AvgColumns(values[0], context);
            case FunctionType.Sum:
                if (values.Length != 1)
                {
                    return new ComputationResult("Sum was executed with the wrong number of parameters!");
                }
                if (values[0].IsValue)
                {
                    return new ComputationResult("Sum was executed with a parameter that was already a scalar value!");
                }
                return Sum(values[0], context);
            case FunctionType.Abs:
                if (values.Length != 1)
                {
                    return new ComputationResult("Abs was executed with the wrong number of parameters!");
                }
                return Abs(values[0], context);
            case FunctionType.Avg:
                if (values.Length != 1)
                {
                    return new ComputationResult("Avg was executed with the wrong number of parameters!");
                }
                if (values[0].IsValue)
                {
                    return new ComputationResult("Avg was executed with a parameter that was already a scalar value!");
                }
                return Avg(values[0], context);
            case FunctionType.E:
                return new ComputationResult((float)Math.E);
            case FunctionType.Pi:
                return new ComputationResult((float)Math.PI);
            case FunctionType.Length:
                if (values.Length != 1)
                {
                    return new ComputationResult("Length was executed with the wrong number of parameters!");
                }
                if (values[0].IsValue)
                {
                    return new ComputationResult("Length can not be applied to a scalar!");
                }
                return Length(values[0], context);
            case FunctionType.LengthColumns:
                if (values.Length != 1)
                {
                    return new ComputationResult("LengthColumns was executed with the wrong number of parameters!");
                }
                if (values[0].IsOdResult)
                {
                    return new ComputationResult("LengthColumns must be applied to a Matrix!");
                }
                return LengthColumns(values[0], context);
            case FunctionType.LengthRows:
                if (values.Length != 1)
                {
                    return new ComputationResult("LengthRows was executed with the wrong number of parameters!");
                }
                if (values[0].IsOdResult)
                {
                    return new ComputationResult("LengthRows must be applied to a Matrix!");
                }
                return LengthRows(values[0], context);
            case FunctionType.ZeroMatrix:
                if (values.Length != 1)
                {
                    return new ComputationResult("ZeroMatrix was executed with the wrong number of parameters!");
                }
                if (values[0].IsValue)
                {
                    return new ComputationResult("ZeroMatrix must be applied to a vector, or a matrix!");
                }
                return ZeroMatrix(values, context);
            case FunctionType.Matrix:
                if (values.Length != 1)
                {
                    return new ComputationResult("Matrix was executed with the wrong number of parameters!");
                }
                if (!values[0].IsVectorResult)
                {
                    return new ComputationResult("Matrix must be applied to a vector!");
                }
                return Matrix(values[0], context);
            case FunctionType.IdentityMatrix:
                if (values.Length != 1)
                {
                    return new ComputationResult("IdentityMatrix was executed with the wrong number of parameters!");
                }
                if (values[0].IsValue)
                {
                    return new ComputationResult("IdentityMatrix must be applied to a vector, or a matrix!");
                }
                return IdentityMatrix(values[0], context);
            case FunctionType.Log:
                if (values.Length != 1)
                {
                    return new ComputationResult("Log must be executed with one parameter!");
                }
                return Log(values, context);
            case FunctionType.Sqrt:
                if (values.Length != 1)
                {
                    return new ComputationResult("Sqrt must be executed with one parameter!");
                }
                return Sqrt(values, context);
            case FunctionType.If:
                if (values.Length != 3)
                {
                    return new ComputationResult("If requires at 3 parameters (condition, valueIfTrue, valueIfFalse)!");
                }
                return ComputeIf(values, context);
            case FunctionType.IfNaN:
                if (values.Length != 2)
                {
                    return new ComputationResult("IfNaN requires 2 parameters (original,replacement)!");
                }
                return ComputeIfNaN(values, context);
            case FunctionType.Normalize:
                if (values.Length != 1)
                {
                    return new ComputationResult("Normalize requires 1 parameter, a matrix to be normalized.");
                }
                return ComputeNormalize(values, context);
            case FunctionType.NormalizeColumns:
                if (values.Length != 1)
                {
                    return new ComputationResult("NormalizeColumns requires 1 parameter, a matrix to be normalized.");
                }
                return ComputeNormalizeColumns(values, context);
            case FunctionType.NormalizeRows:
                if (values.Length != 1)
                {
                    return new ComputationResult("NormalizeRows requires 1 parameter, a matrix to be normalized.");
                }
                return ComputeNormalizeRows(values, context);
            case FunctionType.Max:
                if (values.Length is < 1 or > 2)
                {
                    return new ComputationResult("Max requires 1 or 2 parameters!");
                }
                return ComputeMinMax(values, true, context);
            case FunctionType.Min:
                if (values.Length is < 1 or > 2)
                {
                    return new ComputationResult("Min requires 1 or 2 parameters!");
                }
                return ComputeMinMax(values, false, context);

        }
        return new ComputationResult("An undefined function was executed!");
    }

    private ComputationResult ComputeMinMax(ComputationResult[] values, bool maximum, EvaluationContext context)
    {
        var functionName = maximum ? "Max" : "Min";
        if (values.Length == 1)
        {
            var value = values[0];
            if (value.IsValue)
            {
                return value;
            }

            var data = value.IsVectorResult ? value.VectorData.Data : value.OdData.Data;
            if (data.Length == 0)
            {
                return new ComputationResult($"{functionName} cannot be applied to an empty vector or matrix.");
            }

            return new ComputationResult(maximum ? VectorHelper.Max(data) : VectorHelper.Min(data));
        }

        var left = values[0];
        var right = values[1];
        if (left.IsValue && right.IsValue)
        {
            return new ComputationResult(maximum
                ? VectorHelper.Max(left.LiteralValue, right.LiteralValue)
                : VectorHelper.Min(left.LiteralValue, right.LiteralValue));
        }

        if (left.IsVectorResult && right.IsVectorResult)
        {
            if (left.VectorData.Data.Length != right.VectorData.Data.Length)
            {
                return new ComputationResult($"{functionName} requires vectors of the same length.");
            }

            var outputVector = left.Accumulator ? left.VectorData : context.RentVector(left.VectorData);
            var output = outputVector.Data;
            var leftData = left.VectorData.Data;
            var rightData = right.VectorData.Data;
            if (maximum)
            {
                VectorHelper.Max(output, leftData, rightData);
            }
            else
            {
                VectorHelper.Min(output, leftData, rightData);
            }
            return new ComputationResult(outputVector, true, left.Direction);
        }

        if (left.IsOdResult && right.IsOdResult)
        {
            if (left.OdData.NumberOfRows != right.OdData.NumberOfRows
                || left.OdData.NumberOfColumns != right.OdData.NumberOfColumns)
            {
                return new ComputationResult($"{functionName} requires matrices of the same dimensions.");
            }

            var outputMatrix = left.Accumulator ? left.OdData : context.RentMatrix(left.OdData);
            var output = outputMatrix.Data;
            var leftData = left.OdData.Data;
            var rightData = right.OdData.Data;
            if (maximum)
            {
                VectorHelper.Max(output, leftData, rightData);
            }
            else
            {
                VectorHelper.Min(output, leftData, rightData);
            }
            return new ComputationResult(outputMatrix, true);
        }

        if (left.IsVectorResult && right.IsValue || left.IsValue && right.IsVectorResult)
        {
            var vector = left.IsVectorResult ? left : right;
            var scalar = left.IsValue ? left.LiteralValue : right.LiteralValue;
            var outputVector = vector.Accumulator ? vector.VectorData : context.RentVector(vector.VectorData);
            var output = outputVector.Data;
            var source = vector.VectorData.Data;
            if (maximum)
            {
                VectorHelper.Max(output, source, scalar);
            }
            else
            {
                VectorHelper.Min(output, source, scalar);
            }
            return new ComputationResult(outputVector, true, vector.Direction);
        }

        if (left.IsOdResult && right.IsValue || left.IsValue && right.IsOdResult)
        {
            var matrix = left.IsOdResult ? left : right;
            var scalar = left.IsValue ? left.LiteralValue : right.LiteralValue;
            var outputMatrix = matrix.Accumulator ? matrix.OdData : context.RentMatrix(matrix.OdData);
            var output = outputMatrix.Data;
            var source = matrix.OdData.Data;
            if (maximum)
            {
                VectorHelper.Max(output, source, scalar);
            }
            else
            {
                VectorHelper.Min(output, source, scalar);
            }
            return new ComputationResult(outputMatrix, true);
        }

        var matrixValue = left.IsOdResult ? left : right;
        var vectorValue = left.IsVectorResult ? left : right;
        if (vectorValue.Direction == ComputationResult.VectorDirection.Unassigned)
        {
            return new ComputationResult($"{functionName} cannot combine a matrix and a vector without an assigned orientation.");
        }

        var matrixData = matrixValue.OdData;
        var vectorData = vectorValue.VectorData.Data;
        var vectorLength = vectorData.Length;
        var requiredVectorLength = vectorValue.Direction == ComputationResult.VectorDirection.Vertical
            ? matrixData.NumberOfRows
            : matrixData.NumberOfColumns;
        if (vectorLength != requiredVectorLength)
        {
            return new ComputationResult($"{functionName} requires the vector length to match the matrix dimension for its orientation.");
        }

        var resultMatrix = matrixValue.Accumulator ? matrixData : context.RentMatrix(matrixData);
        var columnCount = matrixData.NumberOfColumns;
        for (int row = 0; row < matrixData.NumberOfRows; row++)
        {
            var sourceRow = matrixData.GetRow(row);
            var outputRow = resultMatrix.GetRow(row);
            if (vectorValue.Direction == ComputationResult.VectorDirection.Vertical)
            {
                if (maximum)
                {
                    VectorHelper.Max(outputRow, sourceRow, vectorData[row]);
                }
                else
                {
                    VectorHelper.Min(outputRow, sourceRow, vectorData[row]);
                }
            }
            else if (maximum)
            {
                VectorHelper.Max(outputRow, sourceRow, vectorData);
            }
            else
            {
                VectorHelper.Min(outputRow, sourceRow, vectorData);
            }
        }
        return new ComputationResult(resultMatrix, true);
    }

    private ComputationResult ComputeNormalizeColumns(ComputationResult[] values, EvaluationContext context)
    {
        var toNormalize = values[0];
        if (toNormalize.IsValue)
        {
            return new ComputationResult($"{Start + 1}:Normalize requires its parameter to be of type Matrix, not a scalar.");
        }
        if (toNormalize.IsVectorResult)
        {
            return new ComputationResult($"{Start + 1}:Normalize requires its parameter to be of type Matrix, not a vector.");
        }
        var writeTo = toNormalize.Accumulator ? toNormalize.OdData : context.RentMatrix(toNormalize.OdData);
        var readFrom = toNormalize.OdData;
        var rowLength = readFrom.RowCategories.Count;
        // This could be executed in parallel if proved to be more efficient
        var columnTotals = context.RentVector(readFrom.ColumnCategories);
        try
        {
            var columnSpan = columnTotals.Data;
            for (int i = 0; i < rowLength; i++)
            {
                var readRow = readFrom.GetRow(i);
                VectorHelper.Add(columnSpan, 0, columnSpan, 0, readRow, 0, readRow.Length);
            }
            System.Threading.Tasks.Parallel.For(0, rowLength, (int i) =>
            {
                var writeRow = writeTo.GetRow(i);
                var readRow = readFrom.GetRow(i);
                var totals = columnTotals.Data;
                for (int j = 0; j < writeRow.Length; j++)
                {
                    writeRow[j] = totals[j] != 0f ? readRow[j] / totals[j] : 0f;
                }
            });
        }
        finally
        {
            context.ReleaseScratch(columnTotals);
        }
        return new ComputationResult(writeTo, true);
    }

    private ComputationResult ComputeNormalizeRows(ComputationResult[] values, EvaluationContext context)
    {
        var toNormalize = values[0];
        if (toNormalize.IsValue)
        {
            return new ComputationResult($"{Start + 1}:Normalize requires its parameter to be of type Matrix, not a scalar.");
        }
        if (toNormalize.IsVectorResult)
        {
            return new ComputationResult($"{Start + 1}:Normalize requires its parameter to be of type Matrix, not a vector.");
        }
        var rowLength = toNormalize.OdData.RowCategories.Count;
        var writeTo = toNormalize.Accumulator ? toNormalize.OdData : context.RentMatrix(toNormalize.OdData);
        var readFrom = toNormalize.OdData;
        System.Threading.Tasks.Parallel.For(0, rowLength, (int i) =>
        {
            var flatWrite = writeTo.GetRow(i);
            var flatRead = readFrom.GetRow(i);
            var denominator = VectorHelper.Sum(flatRead);
            if (denominator != 0f)
            {
                VectorHelper.Divide(flatWrite, flatRead, denominator);
            }
            else if (flatRead == flatWrite)
            {
                // we only need to accumulate if we are going to return a previously accumulated matrix.
                flatWrite.Fill(0f);
            }
        });
        return new ComputationResult(writeTo, true);
    }

    private ComputationResult ComputeNormalize(ComputationResult[] values, EvaluationContext context)
    {
        var toNormalize = values[0];
        if (toNormalize.IsValue)
        {
            return new ComputationResult($"{Start + 1}:Normalize requires its parameter to be of type Matrix, not a scalar.");
        }
        if (toNormalize.IsVectorResult)
        {
            return new ComputationResult($"{Start + 1}:Normalize requires its parameter to be of type Matrix, not a vector.");
        }
        var writeTo = toNormalize.Accumulator ? toNormalize.OdData : context.RentMatrix(toNormalize.OdData);
        var flatWrite = writeTo.Data;
        var flatRead = toNormalize.OdData.Data;
        // sum the whole matrix in parallel using SIMD for each array
        var denominator = VectorHelper.Sum(flatRead);
        if (denominator == 0f)
        {
            // only clear the write array if it was an accumulator
            if (flatRead == flatWrite)
            {
                flatWrite.Clear();
            }
        }
        else
        {
            VectorHelper.Divide(flatWrite, flatRead, denominator);
        }
        return new ComputationResult(writeTo, true);
    }

    private ComputationResult ComputeIfNaN(ComputationResult[] values, EvaluationContext context)
    {
        var condition = values[0];
        var replacement = values[1];
        // both must be the same size
        if (condition.IsValue && replacement.IsValue)
        {
            return new ComputationResult(!float.IsNaN(condition.LiteralValue) ? condition.LiteralValue : replacement.LiteralValue);
        }
        else if (condition.IsVectorResult && replacement.IsVectorResult)
        {
            var saveTo = values[0].Accumulator ? values[0].VectorData : context.RentVector(values[0].VectorData);
            VectorHelper.ReplaceIfNaN(saveTo.Data, condition.VectorData.Data, replacement.VectorData.Data);
            return new ComputationResult(saveTo, true, condition.Direction);
        }
        else if (condition.IsOdResult && replacement.IsOdResult)
        {
            var saveTo = values[0].Accumulator ? values[0].OdData : context.RentMatrix(values[0].OdData);
            int rows = values[0].OdData.RowCategories.Count;
            var flatSave = saveTo.Data;
            var flatCond = condition.OdData.Data;
            var flatRep = replacement.OdData.Data;
            VectorHelper.ReplaceIfNaN(flatSave, flatCond, flatRep);
            return new ComputationResult(saveTo, true);
        }
        return new ComputationResult($"{Start + 1}:The Condition and Replacement case of an IfNaN expression must be of the same dimensionality.");
    }

    private ComputationResult ComputeIf(ComputationResult[] values, EvaluationContext context)
    {
        var condition = values[0];
        var ifTrue = values[1];
        var ifFalse = values[2];
        if ((ifTrue.IsValue & !ifFalse.IsValue)
            || (ifTrue.IsVectorResult & !ifFalse.IsVectorResult)
            || (ifTrue.IsOdResult & !ifFalse.IsOdResult))
        {
            return new ComputationResult($"{Start + 1}:The True and False case of an if expression must be of the same dimensionality.");
        }
        if (condition.IsValue)
        {
            // in all cases we can just move the result to the next level
            return condition.LiteralValue > 0f ? ifTrue : ifFalse;
        }
        else if (condition.IsVectorResult)
        {
            if (ifTrue.IsValue)
            {
                var saveTo = values[0].Accumulator ? values[0].VectorData : context.RentVector(values[0].VectorData);
                var result = saveTo.Data;
                var cond = condition.VectorData.Data;
                var t = ifTrue.LiteralValue;
                var f = ifFalse.LiteralValue;
                for (int i = 0; i < result.Length; i++)
                {
                    result[i] = cond[i] > 0f ? t : f;
                }
                return new ComputationResult(saveTo, true, condition.Direction);
            }
            else if (ifTrue.IsVectorResult)
            {
                var saveTo = values[0].Accumulator ? values[0].VectorData : context.RentVector(values[0].VectorData);
                var result = saveTo.Data;
                var cond = condition.VectorData.Data;
                var t = ifTrue.VectorData.Data;
                var f = ifFalse.VectorData.Data;
                for (int i = 0; i < result.Length; i++)
                {
                    result[i] = cond[i] > 0f ? t[i] : f[i];
                }
                return new ComputationResult(saveTo, true, condition.Direction);
            }
            else
            {
                switch (condition.Direction)
                {
                    case ComputationResult.VectorDirection.Unassigned:
                        return new ComputationResult($"{Start + 1}:The directionality of the condition vector is required when working with a matrix values.");
                    case ComputationResult.VectorDirection.Vertical:
                        {
                            var saveTo = values[1].Accumulator ? values[1].OdData : context.RentMatrix(values[1].OdData);
                            var result = saveTo.Data;
                            var cond = condition.VectorData.Data;
                            var t = ifTrue.OdData.Data;
                            var f = ifFalse.OdData.Data;
                            for (int i = 0; i < cond.Length; i++)
                            {
                                var toAssign = cond[i] > 0 ? t : f;
                                var rowOffset = i * cond.Length;
                                toAssign.Slice(rowOffset, cond.Length).CopyTo(result.Slice(rowOffset, cond.Length));
                            }
                            return new ComputationResult(saveTo, true);
                        }
                    case ComputationResult.VectorDirection.Horizontal:
                        {
                            var saveTo = values[1].Accumulator ? values[1].OdData : context.RentMatrix(values[1].OdData);
                            var result = saveTo.Data;
                            var cond = condition.VectorData.Data;
                            var t = ifTrue.OdData.Data;
                            var f = ifFalse.OdData.Data;
                            for (int i = 0; i < cond.Length; i++)
                            {
                                int rowOffset = i * cond.Length;
                                for (int j = 0; j < cond.Length; j++)
                                {
                                    result[rowOffset + j] = cond[j] > 0 ? t[rowOffset + j] : f[rowOffset + j];
                                }
                            }
                            return new ComputationResult(saveTo, true);
                        }
                }
            }
        }
        if (condition.IsOdResult)
        {
            if (!ifTrue.IsOdResult)
            {
                return new ComputationResult($"{Start + 1}:The True and False cases must be a Matrix when the condition is a matrix.");
            }
            var saveTo = values[0].Accumulator ? values[0].OdData : context.RentMatrix(values[0].OdData);
            // this will never have a remainder
            System.Threading.Tasks.Parallel.For(0, condition.OdData.NumberOfRows, (int row) =>
            {
                var cond = condition.OdData.Data;
                var tr = ifTrue.OdData.Data;
                var fa = ifFalse.OdData.Data;
                var sa = saveTo.Data;
                var columnSize = condition.OdData.NumberOfColumns;
                var start = columnSize * row;
                var end = columnSize * (row + 1);
                for (int i = start; i < end; i++)
                {
                    sa[i] = cond[i] > 0f ? tr[i] : fa[i];
                }
            });

            return new ComputationResult(saveTo, true);
        }
        return new ComputationResult($"{Start + 1}:This combination of parameter types has not been implemented for if!");
    }

    private ComputationResult Log(ComputationResult[] values, EvaluationContext context)
    {
        if (values[0].IsValue)
        {
            return new ComputationResult((float)Math.Log(values[0].LiteralValue));
        }
        else if (values[0].IsVectorResult)
        {
            var saveTo = values[0].Accumulator ? values[0].VectorData : context.RentVector(values[0].VectorData);
            var flat = saveTo.Data;
            var source = values[0].VectorData.Data;
            VectorHelper.Log(flat, source);
            return new ComputationResult(saveTo, true);
        }
        else
        {
            var saveTo = values[0].Accumulator ? values[0].OdData : context.RentMatrix(values[0].OdData);
            var flat = saveTo.Data;
            var source = values[0].OdData.Data;
            VectorHelper.Log(flat, source);
            return new ComputationResult(saveTo, true);
        }
    }

    private ComputationResult Sqrt(ComputationResult[] values, EvaluationContext context)
    {
        if (values[0].IsValue)
        {
            return new ComputationResult((float)Math.Sqrt(values[0].LiteralValue));
        }
        else if (values[0].IsVectorResult)
        {
            var saveTo = values[0].Accumulator ? values[0].VectorData : context.RentVector(values[0].VectorData);
            var source = values[0].VectorData.Data;
            var flat = saveTo.Data;
            // x^0.5 is sqrt
            VectorHelper.Pow(flat, source, 0.5f);
            return new ComputationResult(saveTo, true);
        }
        else
        {
            var saveTo = values[0].Accumulator ? values[0].OdData : context.RentMatrix(values[0].OdData);
            var source = values[0].OdData.Data;
            var flat = saveTo.Data;
            // x^0.5 is sqrt
            VectorHelper.Pow(flat, source, 0.5f);
            return new ComputationResult(saveTo, true);
        }
    }

    private ComputationResult IdentityMatrix(ComputationResult computationResult, EvaluationContext context)
    {
        Matrix ret;
        if (computationResult.IsVectorResult)
        {
            var vector = computationResult.VectorData;
            ret = context.RentMatrix(vector);
        }
        else
        {
            var matrix = computationResult.OdData;
            ret = context.RentMatrix(matrix);
        }
        var step = ret.RowCategories.Count + 1;
        var flatRet = ret.Data;
        for (int i = 0; i < flatRet.Length; i += step)
        {
            flatRet[i] = 1.0f;
        }
        return new ComputationResult(ret, true);
    }

    private ComputationResult Matrix(ComputationResult computationResult, EvaluationContext context)
    {
        var vectorData = computationResult.VectorData;
        var newMatrix = context.RentMatrix(vectorData);
        var rowSize = newMatrix.RowCategories.Count;
        var flatVector = vectorData.Data;
        var flatMatrix = newMatrix.Data;
        switch (computationResult.Direction)
        {
            case ComputationResult.VectorDirection.Unassigned:
                return new ComputationResult("Matrix was executed with an unassigned orientation vector!");
            case ComputationResult.VectorDirection.Vertical:
                // each row is the single value
                for (int i = 0; i < flatVector.Length; i++)
                {
                    VectorHelper.Set(flatMatrix.Slice(i * rowSize, rowSize), flatVector[i]);
                }
                break;
            case ComputationResult.VectorDirection.Horizontal:
                // each column is the single value
                for (int i = 0; i < newMatrix.NumberOfRows; i++)
                {
                    flatVector.CopyTo(newMatrix.GetRow(i));
                }
                break;
        }
        return new ComputationResult(newMatrix, true);
    }

    private ComputationResult ZeroMatrix(ComputationResult[] values, EvaluationContext context)
    {
        if (values[0].VectorData != null)
        {
            return new ComputationResult(context.RentMatrix(values[0].VectorData), true);
        }
        else
        {
            return new ComputationResult(context.RentMatrix(values[0].OdData), true);
        }
    }

    private ComputationResult Avg(ComputationResult computationResult, EvaluationContext context)
    {
        if (computationResult.IsVectorResult)
        {
            var flat = computationResult.VectorData.Data;
            return new ComputationResult(VectorHelper.Sum(flat) / flat.Length);
        }
        else
        {
            var flat = computationResult.OdData.Data;
            return new ComputationResult(VectorHelper.Sum(flat) / flat.Length);
        }
    }

    private ComputationResult Abs(ComputationResult computationResult, EvaluationContext context)
    {
        if (computationResult.IsValue)
        {
            return new ComputationResult(Math.Abs(computationResult.LiteralValue));
        }
        else if (computationResult.IsVectorResult)
        {
            var retVector = computationResult.Accumulator ? computationResult.VectorData : context.RentVector(computationResult.VectorData);
            var flat = retVector.Data;
            VectorHelper.Abs(flat, computationResult.VectorData.Data);
            return new ComputationResult(retVector, true);
        }
        else
        {
            var retMatrix = computationResult.Accumulator ? computationResult.OdData : context.RentMatrix(computationResult.OdData);
            var flat = retMatrix.Data;
            VectorHelper.Abs(flat, computationResult.OdData.Data);
            return new ComputationResult(retMatrix, true);
        }
    }

    private ComputationResult Sum(ComputationResult computationResult, EvaluationContext context)
    {
        if (computationResult.IsVectorResult)
        {
            return new ComputationResult(VectorHelper.Sum(computationResult.VectorData.Data));
        }
        else if (computationResult.IsOdResult)
        {
            var data = computationResult.OdData.Data;
            var total = VectorHelper.Sum(data);
            return new ComputationResult(total);
        }
        return new ComputationResult("Unknown data type to sum!");
    }

    private ComputationResult TransposeOd(ComputationResult computationResult, EvaluationContext context)
    {
        var ret = computationResult.Accumulator ? computationResult.OdData : context.RentMatrix(computationResult.OdData);
        var flatRet = ret.Data;
        var flatOrigin = computationResult.OdData.Data;
        var rowLength = ret.RowCategories.Count;
        for (int i = 0; i < rowLength; i++)
        {
            for (int j = i + 1; j < rowLength; j++)
            {
                var temp = flatOrigin[i * rowLength + j];
                flatRet[i * rowLength + j] = flatOrigin[j * rowLength + i];
                flatRet[j * rowLength + i] = temp;
            }
        }
        // if this is a new matrix copy the diagonal
        if (!computationResult.Accumulator)
        {
            for (int i = 0; i < rowLength; i++)
            {
                flatRet[i * rowLength] = flatOrigin[i * rowLength];
            }
        }
        return new ComputationResult(ret, true);
    }

    private ComputationResult SumColumns(ComputationResult computationResult, EvaluationContext context)
    {
        var ret = context.RentVector(computationResult.OdData.RowCategories);
        var flatRet = ret.Data;
        var flatData = computationResult.OdData.Data;
        var rowSize = ret.Categories.Count;
        for (int i = 0; i < flatRet.Length; i++)
        {
            VectorHelper.Add(flatRet, 0, flatRet, 0, flatData, i * rowSize, rowSize);
        }
        return new ComputationResult(ret, true, ComputationResult.VectorDirection.Horizontal);
    }

    private ComputationResult SumRows(ComputationResult computationResult, EvaluationContext context)
    {
        var ret = context.RentVector(computationResult.OdData.RowCategories);
        var flatRet = ret.Data;
        var flatData = computationResult.OdData;
        var rowSize = ret.Categories.Count;
        for (int i = 0; i < flatRet.Length; i++)
        {
            flatRet[i] = VectorHelper.Sum(flatData.GetRow(i));
        }
        return new ComputationResult(ret, true, ComputationResult.VectorDirection.Vertical);
    }

    private ComputationResult AvgColumns(ComputationResult computationResult, EvaluationContext context)
    {
        var data = computationResult.OdData;
        var ret = context.RentVector(data.RowCategories);
        var flatRet = ret.Data;
        var flatData = data.Data;
        var rowSize = ret.Categories.Count;
        for (int i = 0; i < flatRet.Length; i++)
        {
            VectorHelper.Add(flatRet, 0, flatRet, 0, flatData, i * rowSize, rowSize);
        }
        VectorHelper.Multiply(flatRet, flatRet, 1.0f / flatRet.Length);
        return new ComputationResult(ret, true, ComputationResult.VectorDirection.Horizontal);
    }

    private ComputationResult AvgRows(ComputationResult computationResult, EvaluationContext context)
    {
        var data = computationResult.OdData;
        var ret = context.RentVector(data.RowCategories);
        var flatRet = ret.Data;
        var rowSize = ret.Categories.Count;
        for (int i = 0; i < flatRet.Length; i++)
        {
            flatRet[i] = VectorHelper.Sum(data.GetRow(i));
        }
        VectorHelper.Multiply(flatRet, flatRet, 1.0f / flatRet.Length);
        return new ComputationResult(ret, true, ComputationResult.VectorDirection.Vertical);
    }

    private ComputationResult Length(ComputationResult computationResult, EvaluationContext context)
    {
        if (computationResult.IsOdResult)
        {
            return new ComputationResult(computationResult.OdData.Data.Length);
        }
        if (computationResult.IsVectorResult)
        {
            return new ComputationResult(computationResult.VectorData.Data.Length);
        }
        return new ComputationResult("An unknown data type was processed through Length!");
    }

    private ComputationResult LengthRows(ComputationResult computationResult, EvaluationContext context)
    {
        if (computationResult.IsOdResult)
        {
            var data = computationResult.OdData;
            var ret = context.RentVector(data.RowCategories);
            var flatRet = ret.Data;
            var flatData = data.Data;
            VectorHelper.Set(flatData, flatRet.Length);
            return new ComputationResult(ret, true, ComputationResult.VectorDirection.Vertical);
        }
        return new ComputationResult("An unknown data type was processed through LengthRows!");
    }

    private ComputationResult LengthColumns(ComputationResult computationResult, EvaluationContext context)
    {
        if (computationResult.IsOdResult)
        {
            var data = computationResult.OdData;
            var ret = context.RentVector(data.RowCategories);
            var flatRet = ret.Data;
            var flatData = data.Data;
            VectorHelper.Set(flatData, flatRet.Length);
            return new ComputationResult(ret, true, ComputationResult.VectorDirection.Horizontal);
        }
        return new ComputationResult("An unknown data type was processed through LengthColumns!");
    }
}
