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
using TMG.Frameworks.Data.Processing.AST;
namespace TMG.Test.Processing;

[TestClass]
public class TestEvaluateVector
{
    [TestMethod]
    public void LargeVectorMathFMA()
    {
        var map = MapHelper.LoadMap(MapHelper.WriteCSV(2000));
        var a = new Vector(map);
        var b = new Vector(map);
        var c = new Vector(map);
        var eval = new EvaluateVector()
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
    public void RepeatedPooledEvaluationPreservesInputsAndResults()
    {
        var categories = MapHelper.LoadMap(MapHelper.WriteCSV(2300));
        using var a = new Vector(categories);
        using var b = new Vector(categories);
        a.Data.Fill(1f);
        b.Data.Fill(2f);
        var evaluator = new EvaluateVector
        {
            Expression = Helper.CreateParameter("(A + B) / 2"),
            Variables = [Helper.CreateParameter(a, "A"), Helper.CreateParameter(b, "B")]
        };
        for (int i = 0; i < 3; i++)
        {
            using var result = evaluator.Invoke();
            Assert.AreEqual(1f, a.Data[0], "Input A was modified.");
            Assert.AreEqual(2f, b.Data[0], "Input B was modified.");
            Assert.AreEqual(1.5f, result.Data[0]);
            Assert.AreEqual(1.5f, result.Data[^1]);
        }
    }

    [TestMethod]
    [DataRow(3, "A * 2 + 3", 5f)]
    [DataRow(2300, "A * 2 + 3", 5f)]
    [DataRow(2300, "2 * A + 3", 5f)]
    [DataRow(2300, "A * B + (A * 2 + 3)", 7f)]
    public void OptimizedVectorFmaMatchesUnoptimizedEvaluation(int size, string text, float expected)
    {
        var categories = MapHelper.LoadMap(MapHelper.WriteCSV(size));
        using var a = new Vector(categories);
        using var b = new Vector(categories);
        a.Data.Fill(1f);
        b.Data.Fill(2f);
        var variables = new XTMF2.IModule[] { Helper.CreateParameter(a, "A"), Helper.CreateParameter(b, "B") };
        string? error = null;
        var buffer = text.ToCharArray();
        Assert.IsTrue(Expression.Compile(buffer, 0, buffer.Length, out var unoptimized, ref error), error);
        using var reference = unoptimized.Evaluate(variables).VectorData;
        Assert.AreEqual(expected, reference.Data[0]);
        var evaluator = new EvaluateVector
        {
            Expression = Helper.CreateParameter(text),
            Variables = variables
        };
        for (int i = 0; i < 3; i++)
        {
            using var result = evaluator.Invoke();
            CollectionAssert.AreEqual(reference.Data.ToArray(), result.Data.ToArray());
        }
        Assert.AreEqual(1f, a.Data[0]);
        Assert.AreEqual(2f, b.Data[0]);
    }
}

