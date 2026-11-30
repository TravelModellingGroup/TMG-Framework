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
public class VectorTest
{
    [TestMethod]
    public void CreateVector()
    {
        var map = CreateMap();
        var vector = new Vector(map);
        var flatData = vector.Data;
        for (int i = 0; i < flatData.Length; i++)
        {
            flatData[i] = i;
        }
        Assert.AreEqual(0, vector[2]);
        Assert.AreEqual(1, vector[4]);
        Assert.AreEqual(2, vector[6]);
        Assert.AreEqual(3, vector[8]);
        Assert.AreEqual(4, vector[10]);
        Assert.AreEqual(0, vector[12]);
    }

    [TestMethod]
    public void PooledVectorsPreserveCategoryLength()
    {
        var map = CreateMap();
        using var vector = new Vector(map, MemoryPool<float>.Shared);
        using var shapedVector = new Vector(vector, MemoryPool<float>.Shared);

        Assert.AreEqual(map.Count, vector.Count);
        Assert.AreEqual(map.Count, vector.Data.Length);
        Assert.AreEqual(map.Count, shapedVector.Count);
        Assert.AreEqual(map.Count, shapedVector.Data.Length);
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
