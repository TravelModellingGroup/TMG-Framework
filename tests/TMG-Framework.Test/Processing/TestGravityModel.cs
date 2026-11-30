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

namespace TMG.Test.Processing;

[TestClass]
public class TestGravityModel
{
    [TestMethod]
    public void Gravity2D()
    {
        var categories = MapHelper.LoadMap(MapHelper.WriteCSV(2));
        var friction = new Matrix(categories, categories);
        friction.Data[0] = 0.25f;
        friction.Data[1] = 0.75f;
        friction.Data[2] = 2f;
        friction.Data[3] = 2f;
        var production = new Vector(categories);
        production.Data[0] = 2;
        production.Data[1] = 2;
        var attraction = new Vector(categories);
        attraction.Data[0] = 1.5f;
        attraction.Data[1] = 2.5f;
        var gm = new Evaluate2DGravityModel()
        {
            Attraction = Helper.CreateParameter(attraction),
            Production = Helper.CreateParameter(production),
            Friction = Helper.CreateParameter(friction),
            MaxError = Helper.CreateParameter(0.00001f),
            MaxIterations = Helper.CreateParameter(100)
        };
        using var ret = gm.Invoke();
        var result = ret.Data;
        Assert.AreSame(categories, ret.RowCategories);
        Assert.AreEqual(0.5f, result[0], 0.0001f);
        Assert.AreEqual(1.5f, result[1], 0.0001f);
        Assert.AreEqual(1f, result[2], 0.0001f);
        Assert.AreEqual(1f, result[3], 0.0001f);
    }

    [TestMethod]
    public void Gravity2DRepeatedRunsClearZeroProductionRows()
    {
        var categories = MapHelper.LoadMap(MapHelper.WriteCSV(2));
        using var friction = new Matrix(categories, categories);
        friction.Data.Fill(1f);
        using var production = new Vector(categories);
        production.Data.Fill(2f);
        using var attraction = new Vector(categories);
        attraction.Data.Fill(2f);
        var gm = new Evaluate2DGravityModel()
        {
            Attraction = Helper.CreateParameter(attraction),
            Production = Helper.CreateParameter(production),
            Friction = Helper.CreateParameter(friction),
            MaxError = Helper.CreateParameter(0.00001f),
            MaxIterations = Helper.CreateParameter(100)
        };

        using (var first = gm.Invoke())
        {
            Assert.AreEqual(1f, first.Data[0], 0.0001f);
        }

        production.Data[0] = 0f;
        using var result = gm.Invoke();
        Assert.AreEqual(4, result.Data.Length);
        Assert.AreEqual(0f, result.Data[0]);
        Assert.AreEqual(0f, result.Data[1]);
        Assert.AreEqual(1f, result.Data[2], 0.0001f);
        Assert.AreEqual(1f, result.Data[3], 0.0001f);
    }
}
