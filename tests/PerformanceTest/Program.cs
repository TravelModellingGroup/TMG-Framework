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
using System;
using System.Diagnostics;
using TMG;
using TMG.Processing;
using Microsoft.VisualStudio.TestTools.UnitTesting;

[assembly: DoNotParallelize]

namespace PerformanceTest
{
    class Program
    {
        static void PerfTest(string runName, Action toRun, int times)
        {
            for (int i = 0; i < 3; i++)
            {
                toRun();
            }
            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect();
            var allocatedBefore = GC.GetTotalAllocatedBytes(true);
            var gen2Before = GC.CollectionCount(2);
            var watch = Stopwatch.StartNew();
            for (int i = 0; i < times; i++)
            {
                toRun();
            }
            watch.Stop();
            var allocated = GC.GetTotalAllocatedBytes(true) - allocatedBefore;
            var memory = GC.GetGCMemoryInfo();
            using var process = Process.GetCurrentProcess();
            Console.WriteLine($"{runName}: runs={times}, elapsed={watch.Elapsed.TotalMilliseconds:F2} ms, " +
                $"allocated/run={allocated / times:N0} bytes, gen2={GC.CollectionCount(2) - gen2Before}, " +
                $"heap={memory.HeapSizeBytes:N0}, committed={memory.TotalCommittedBytes:N0}, " +
                $"working-set={process.WorkingSet64:N0}");
        }

        static void Main(string[] args)
        {
            const int size = 2300;
            const int iterations = 20;
            var categories = MapHelper.LoadMap(MapHelper.WriteCSV(size));
            using var a = new Matrix(categories,categories);
            using var b = new Matrix(categories,categories);
            using var c = new Matrix(categories,categories);
            a.Data.Fill(1f);
            b.Data.Fill(2f);
            c.Data.Fill(3f);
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
            string error = null;
            Assert.IsTrue(eval.RuntimeValidation(ref error), error);
            PerfTest("Matrix Computation", () =>
            {
                using var result = eval.Invoke();
                Assert.AreEqual(size * size, result.Data.Length);
                Assert.AreEqual(11f, result.Data[0]);
                Assert.AreEqual(11f, result.Data[^1]);
            }, iterations);

            var scalar = new EvaluateScalar
            {
                Expression = Helper.CreateParameter("Sum(A * B + (C * 2 + 3))"),
                Variables = eval.Variables
            };
            PerfTest("Scalar Reduction", () =>
            {
                Assert.AreEqual(11f * size * size, scalar.Invoke(), 0.5f);
            }, iterations);

            using var v = new Vector(categories);
            using var w = new Vector(categories);
            v.Data.Fill(1f);
            w.Data.Fill(2f);
            var vector = new EvaluateVector
            {
                Expression = Helper.CreateParameter("A * B + (A * 2 + 3)"),
                Variables = new[] { Helper.CreateParameter(v, "A"), Helper.CreateParameter(w, "B") }
            };
            PerfTest("Vector Computation", () =>
            {
                using var result = vector.Invoke();
                Assert.AreEqual(size, result.Data.Length);
                Assert.AreEqual(7f, result.Data[0]);
                Assert.AreEqual(7f, result.Data[^1]);
            }, iterations);
        }
    }
}