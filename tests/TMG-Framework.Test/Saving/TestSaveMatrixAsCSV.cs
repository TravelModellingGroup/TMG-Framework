/*
    Copyright 2018 University of Toronto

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

using TMG.Saving;
using TMG.Test.Utilities;

namespace TMG.Test.Saving;

[TestClass]
public class TestSaveMatrixAsCSV
{
    [TestMethod]
    public void SaveMatrixAsCSVAsMatrix()
    {
        SaveMatrixAsCSV module = new SaveMatrixAsCSV()
        {
            FirstIndexHeader = Helper.CreateParameter("First"),
            SecondIndexHeader = Helper.CreateParameter("Second"),
            DataIndexHeader = Helper.CreateParameter("Data"),
            ThirdNormalized = Helper.CreateParameter(false),
            Compressed = Helper.CreateParameter(false)
        };
        var categories = MapHelper.LoadMap(MapHelper.WriteCSV(2000));
        var a = new Matrix(categories, categories);
        module.Matrix = Helper.CreateParameter(a);
        var fileName = Path.GetTempFileName();
        try
        {
            using (var writeStream = Helper.CreateWriteStreamFromFile(fileName))
            {
                module.WriteTo = Helper.CreateParameter(writeStream);
                module.Invoke();
            }
        }
        finally
        {
            FileInfo file = new FileInfo(fileName);
            if (file.Exists)
            {
                file.Delete();
            }
        }
    }

    [TestMethod]
    public void SaveMatrixAsCSVMatrixPreservesCellValues()
    {
        var categories = MapHelper.LoadMap(2);
        var matrix = new Matrix(categories, categories);
        matrix.Data[0] = 1.0f;
        matrix.Data[1] = 2.0f;
        matrix.Data[2] = 3.0f;
        matrix.Data[3] = 4.0f;
        var fileName = Path.GetTempFileName();

        try
        {
            var module = new SaveMatrixAsCSV()
            {
                Matrix = Helper.CreateParameter(matrix),
                FirstIndexHeader = Helper.CreateParameter("First"),
                SecondIndexHeader = Helper.CreateParameter("Second"),
                DataIndexHeader = Helper.CreateParameter("Data"),
                ThirdNormalized = Helper.CreateParameter(false),
                Compressed = Helper.CreateParameter(false)
            };
            using (var writeStream = Helper.CreateWriteStreamFromFile(fileName))
            {
                module.WriteTo = Helper.CreateParameter(writeStream);
                module.Invoke();
            }

            using var readStream = Helper.CreateReadStreamFromFile(fileName);
            var loadedMatrix = new TMG.Loading.LoadMatrixFromCSVMatrix()
            {
                Input = Helper.CreateParameter(readStream),
                RowCategories = Helper.CreateParameter(categories),
                ColumnCategories = Helper.CreateParameter(categories),
                Compressed = Helper.CreateParameter(false)
            }.Invoke();
            string? error = null;
            Assert.IsTrue(MatrixHelper.Compare(matrix, loadedMatrix, ref error), error);
        }
        finally
        {
            File.Delete(fileName);
        }
    }

    [TestMethod]
    public void SaveMatrixAsCSVAsMatrixAndLoad()
    {
        SaveMatrixAsCSV module = new SaveMatrixAsCSV()
        {
            FirstIndexHeader = Helper.CreateParameter("First"),
            SecondIndexHeader = Helper.CreateParameter("Second"),
            DataIndexHeader = Helper.CreateParameter("Data"),
            ThirdNormalized = Helper.CreateParameter(false),
            Compressed = Helper.CreateParameter(true)
        };
        var categories = MapHelper.LoadMap(MapHelper.WriteCSV(2000));
        var a = new Matrix(categories, categories);
        module.Matrix = Helper.CreateParameter(a);
        var fileName = Path.GetTempFileName();
        try
        {
            using (var writeStream = Helper.CreateWriteStreamFromFile(fileName))
            {
                module.WriteTo = Helper.CreateParameter(writeStream);
                module.Invoke();
            }
            // Now that the matrix has been saved attempt to load it back in.
            using (var readStream = Helper.CreateReadStreamFromFile(fileName))
            {
                var readMatrix = new TMG.Loading.LoadMatrixFromCSVMatrix()
                {
                    Input = Helper.CreateParameter(readStream),
                    RowCategories = Helper.CreateParameter(categories),
                    ColumnCategories = Helper.CreateParameter(categories),
                    Compressed = Helper.CreateParameter(true)
                }.Invoke();
                string? error = null;
                Assert.IsTrue(MatrixHelper.Compare(a, readMatrix, ref error), error);
            }
        }
        finally
        {
            FileInfo file = new FileInfo(fileName);
            if (file.Exists)
            {
                file.Delete();
            }
        }
    }

    [TestMethod]
    public void SaveMatrixAsCSVAsThirdNormalized()
    {
        SaveMatrixAsCSV module = new SaveMatrixAsCSV()
        {
            FirstIndexHeader = Helper.CreateParameter("First"),
            SecondIndexHeader = Helper.CreateParameter("Second"),
            DataIndexHeader = Helper.CreateParameter("Data"),
            ThirdNormalized = Helper.CreateParameter(true),
            Compressed = Helper.CreateParameter(false)
        };
        var categories = MapHelper.LoadMap(MapHelper.WriteCSV(2000));
        var a = new Matrix(categories, categories);
        module.Matrix = Helper.CreateParameter(a);
        var fileName = Path.GetTempFileName();
        try
        {
            using (var writeStream = Helper.CreateWriteStreamFromFile(fileName))
            {
                module.WriteTo = Helper.CreateParameter(writeStream);
                module.Invoke();
            }
        }
        finally
        {
            FileInfo file = new FileInfo(fileName);
            if (file.Exists)
            {
                file.Delete();
            }
        }
    }

    [TestMethod]
    public void SaveMatrixAsCSVAsThirdNormalizedAndLoad()
    {
        SaveMatrixAsCSV module = new SaveMatrixAsCSV()
        {
            FirstIndexHeader = Helper.CreateParameter("First"),
            SecondIndexHeader = Helper.CreateParameter("Second"),
            DataIndexHeader = Helper.CreateParameter("Data"),
            ThirdNormalized = Helper.CreateParameter(true),
            Compressed = Helper.CreateParameter(true)
        };
        var categories = MapHelper.LoadMap(MapHelper.WriteCSV(2000));
        var a = new Matrix(categories, categories);
        module.Matrix = Helper.CreateParameter(a);
        var fileName = Path.GetTempFileName();
        try
        {
            using (var writeStream = Helper.CreateWriteStreamFromFile(fileName))
            {
                module.WriteTo = Helper.CreateParameter(writeStream);
                module.Invoke();
            }
            // Now that the matrix has been saved attempt to load it back in.
            using (var readStream = Helper.CreateReadStreamFromFile(fileName))
            {
                var readMatrix = new TMG.Loading.LoadMatrixFromCSVThirdNormalized()
                {
                    Input = Helper.CreateParameter(readStream),
                    RowCategories = Helper.CreateParameter(categories),
                    ColumnCategories = Helper.CreateParameter(categories),
                    OriginColumn = Helper.CreateParameter(0),
                    DestinationColumn = Helper.CreateParameter(1),
                    DataColumn = Helper.CreateParameter(2),
                    Compressed = Helper.CreateParameter(true)
                }.Invoke();
                string? error = null;
                Assert.IsTrue(MatrixHelper.Compare(a, readMatrix, ref error), error);
            }
        }
        finally
        {
            FileInfo file = new FileInfo(fileName);
            if (file.Exists)
            {
                file.Delete();
            }
        }
    }
}
