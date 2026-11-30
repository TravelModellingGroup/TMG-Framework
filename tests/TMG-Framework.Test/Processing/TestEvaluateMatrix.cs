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

    [TestMethod]
    public void ConcurrentInvocationsPreserveInputsAndPreviouslyReturnedResults()
    {
        var categories = MapHelper.LoadMap(MapHelper.WriteCSV(2));
        using var input = new Matrix(categories, categories);
        input.Data.Fill(2f);
        var evaluator = new EvaluateMatrix
        {
            Expression = Helper.CreateParameter("A + Sum(A + 1)"),
            Variables = [Helper.CreateParameter(input, "A")]
        };
        var outputs = new Matrix[16];
        try
        {
            Parallel.For(0, outputs.Length, i => outputs[i] = evaluator.Invoke());
            foreach (var output in outputs)
            {
                CollectionAssert.AreEqual(new[] { 14f, 14f, 14f, 14f }, output.Data.ToArray());
            }
            outputs[0].Data.Fill(99f);
            Assert.AreEqual(14f, outputs[1].Data[0]);
            Assert.AreEqual(2f, input.Data[0]);
        }
        finally
        {
            foreach (var output in outputs)
            {
                output?.Dispose();
            }
        }
    }

    [TestMethod]
    public void EvaluatorsRecompileChangesAndDoNotReuseAnAstAfterCompilationFails()
    {
        var categories = MapHelper.LoadMap(MapHelper.WriteCSV(2));
        using var matrix = new Matrix(categories, categories);
        using var vector = new Vector(categories);
        matrix.Data.Fill(1f);
        vector.Data.Fill(1f);
        var text = new MutableExpressionSource { Text = "A + 1" };
        var matrixEvaluator = new EvaluateMatrix
        {
            Expression = text,
            Variables = [Helper.CreateParameter(matrix, "A")]
        };
        var vectorEvaluator = new EvaluateVector
        {
            Expression = text,
            Variables = [Helper.CreateParameter(vector, "A")]
        };
        var scalarEvaluator = new EvaluateScalar
        {
            Expression = text,
            Variables = [Helper.CreateParameter(1f, "A")]
        };

        void AssertValues(float expected)
        {
            using var matrixResult = matrixEvaluator.Invoke();
            using var vectorResult = vectorEvaluator.Invoke();
            Assert.AreEqual(expected, matrixResult.Data[0]);
            Assert.AreEqual(expected, vectorResult.Data[0]);
            Assert.AreEqual(expected, scalarEvaluator.Invoke());
        }

        AssertValues(2f);
        text.Text = "(";
        for (int i = 0; i < 2; i++)
        {
            Helper.ThrowsException<XTMF2.XTMFRuntimeException>(() => { using var result = matrixEvaluator.Invoke(); });
            Helper.ThrowsException<XTMF2.XTMFRuntimeException>(() => { using var result = vectorEvaluator.Invoke(); });
            Helper.ThrowsException<XTMF2.XTMFRuntimeException>(() => scalarEvaluator.Invoke());
        }
        text.Text = "A + 2";
        AssertValues(3f);
    }

    private sealed class MutableExpressionSource : XTMF2.BaseFunction<string>
    {
        public string Text = string.Empty;
        public override string Invoke() => Text;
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

