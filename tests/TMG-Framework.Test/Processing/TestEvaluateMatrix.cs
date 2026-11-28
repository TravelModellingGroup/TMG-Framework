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

using TMG.Processing;
using TMG.Test.Utilities;
using ScalarBaseFunction = XTMF2.BaseFunction<float>;

namespace TMG.Test.Processing;

[TestClass]
public class TestEvaluateMatrix
{
    [TestMethod]
    public void InvokePreloadsEachVariableOnce()
    {
        var categories = MapHelper.LoadMap(MapHelper.WriteCSV(2));
        var matrix = new Matrix(categories, categories);
        matrix.Data[0] = 1f;
        matrix.Data[1] = 2f;
        matrix.Data[2] = 3f;
        matrix.Data[3] = 4f;
        var scalar = new CountingScalarSource(2f) { Name = "S" };
        var eval = new EvaluateMatrix()
        {
            Expression = Helper.CreateParameter("S * M + S"),
            Variables = new XTMF2.IModule[]
            {
                scalar,
                Helper.CreateParameter(matrix, "M")
            }
        };

        var result = eval.Invoke();

        Assert.AreEqual(1, scalar.InvocationCount);
        CollectionAssert.AreEqual(new[] { 4f, 6f, 8f, 10f }, result.Data.ToArray());
    }

    [TestMethod]
    public void LargeMatrixMathFMA()
    {
        var categories = MapHelper.LoadMap(MapHelper.WriteCSV(2000));
        var a = new Matrix(categories, categories);
        var b = new Matrix(categories, categories);
        var c = new Matrix(categories, categories);
        var eval = new EvaluateMatrix()
        {
            Expression = Helper.CreateParameter("A * B + (C * 2 + 3)"),
            Variables = new[]
            {
                    Helper.CreateParameter(a, "A"),
                    Helper.CreateParameter(b, "B"),
                    Helper.CreateParameter(c, "C"),
                }
        };
        string? error = null;
        Assert.IsTrue(eval.RuntimeValidation(ref error), error);
        var res = eval.Invoke();
        Assert.IsNotNull(res);
    }

    private sealed class CountingScalarSource(float value) : ScalarBaseFunction
    {
        public int InvocationCount;

        public override float Invoke()
        {
            Interlocked.Increment(ref InvocationCount);
            return value;
        }
    }
}

