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

using System.Buffers;

namespace TMG.Test.Data;

[TestClass]
public class MatrixTest
{
    [TestMethod]
    public void CreateMatrix()
    {
        var categories = CreateMap();
        var matrix = new Matrix(categories, categories);
    }

    [TestMethod]
    public void PooledConstructorsClearDirtyStorage()
    {
        var categories = CreateMap();
        using var pool = new DirtyMemoryPool();
        using var vector = new Vector(categories);
        using var source = new Matrix(categories, categories);
        source.Data.Fill(9f);
        using var fromCategories = new Matrix(categories, categories, pool);
        using var fromVector = new Matrix(vector, pool);
        using var fromMatrix = new Matrix(source, pool);

        foreach (var matrix in new[] { fromCategories, fromVector, fromMatrix })
        {
            Assert.AreEqual(categories.Count * categories.Count, matrix.Data.Length);
            foreach (var value in matrix.Data)
            {
                Assert.AreEqual(0f, value);
            }
        }
        Assert.AreEqual(9f, source.Data[0]);
    }

    private sealed class DirtyMemoryPool : MemoryPool<float>
    {
        public override int MaxBufferSize => MemoryPool<float>.Shared.MaxBufferSize;

        public override IMemoryOwner<float> Rent(int minBufferSize = -1)
        {
            var owner = MemoryPool<float>.Shared.Rent(minBufferSize);
            owner.Memory.Span.Fill(7f);
            return owner;
        }

        protected override void Dispose(bool disposing) { }
    }

    [TestMethod]
    public void GetSparseRowIndex()
    {
        var categories = CreateMap();
        var matrix = new Matrix(categories, categories);
        var size = matrix.RowCategories.Count;
        Assert.AreEqual(0, matrix.GetSparseRowIndex(2));
        Assert.AreEqual(size * (3 - 1), matrix.GetSparseRowIndex(6));
        Assert.AreEqual(size * (2 - 1), matrix.GetSparseRowIndex(4));
        Assert.AreEqual(size * (size - 1), matrix.GetSparseRowIndex(10));
        Assert.AreEqual(-1, matrix.GetSparseRowIndex(11));
    }

    [TestMethod]
    public void GetFlatRowIndex()
    {
        var categories = CreateMap();
        var matrix = new Matrix(categories, categories);
        var size = matrix.RowCategories.Count;
        Assert.AreEqual(0, matrix.GetFlatRowIndex(0));
        Assert.AreEqual(size * 1, matrix.GetFlatRowIndex(1));
        Assert.AreEqual(size * 2, matrix.GetFlatRowIndex(2));
        Assert.AreEqual(size * (size - 1), matrix.GetFlatRowIndex(size - 1));
        Assert.AreEqual(-1, matrix.GetSparseRowIndex(7));
    }

    private static Categories CreateMap()
    {
        string? error = null;
        if (!Categories.CreateCategories(new List<int>() { 2, 6, 4, 8, 10 }, out var categories, ref error))
        {
            Assert.Fail(error);
        }
        return categories;
    }
}
