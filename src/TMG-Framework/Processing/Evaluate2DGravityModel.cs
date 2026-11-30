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
using System.Linq;
using TMG.Utilities;

namespace TMG.Processing;

[Module(Name = "Evaluate 2D Gravity Model", Description = "Evaluate the result of the 2D Gravity model.",
DocumentationLink = "http://tmg.utoronto.ca/doc/2.0")]
public sealed class Evaluate2DGravityModel : BaseFunction<Matrix>
{
    [SubModule(Name = "Production", Required = true, Index = 0, Description = "The production vector for the gravity model.")]
    public IFunction<Vector> Production = null!;

    [SubModule(Name = "Attraction", Required = true, Index = 1, Description = "The attraction vector for the gravity model.")]
    public IFunction<Vector> Attraction = null!;

    [SubModule(Name = "Friction", Required = true, Index = 2, Description = "The friction matrix for the gravity model.")]
    public IFunction<Matrix> Friction = null!;

    [Parameter(Name = "Max Iterations", Index = 3, DefaultValue = "100", Description = "The maximum number of iterations before terminating.")]
    public IFunction<int> MaxIterations = null!;

    [Parameter(Name = "Max Error", Index = 4, DefaultValue = "0.05", Description = "The maximum amount of error before terminating.")]
    public IFunction<float> MaxError = null!;

    public enum Balance
    {
        NoBalancing,
        AverageProductionAttraction,
        MatchToProduction,
        MatchToAttraction
    }

    [SubModule(Name = "Spatial Aggregation Map", Required = false, Index = 5, Description = "Optional category map for balancing production and attraction within each destination category. If omitted, balancing is global.")]
    public IFunction<CategoryMap>? SpatialAggregationMap;

    [Parameter(Name = "Production Attraction Balancing", Index = 6, DefaultValue = nameof(Balance.MatchToProduction), Description = "The method used to balance production and attraction before running the gravity model.")]
    public IFunction<Balance>? BalanceFunction;

    private static void Apply(Matrix ret, Matrix friction, Vector production,
        Vector attraction, Vector attractionStar, Memory<float> columnTotals)
    {
        var parallelOptions = new ParallelOptions() { MaxDegreeOfParallelism = Environment.ProcessorCount };
        Parallel.For(0, production.Count, parallelOptions, flatOrigin =>
        {
            var sProduction = production.Data;
            // check to see if there is no production, if not skip this
            if (sProduction[flatOrigin] > 0)
            {
                var length = sProduction.Length;
                var rowIndex = length * flatOrigin;
                var sAttraction = attraction.Data;
                var sFriction = friction.Data.Slice(rowIndex, length);
                var sRet = ret.Data.Slice(rowIndex, length);
                var sAttractionStar = attractionStar.Data;

                var sumAf = VectorHelper.Multiply3AndSum(sFriction, sAttraction, sAttractionStar);
                sumAf = sProduction[flatOrigin] / sumAf;
                if (float.IsInfinity(sumAf) | float.IsNaN(sumAf))
                {
                    // this needs to be 0f, otherwise we will be making the attractions have to be balanced higher
                    sumAf = 0f;
                }
                VectorHelper.Multiply(sRet, sFriction, sAttraction, sAttractionStar, sumAf);
            }
        });

        var columnCount = columnTotals.Length;
        Parallel.For(0, columnCount, parallelOptions, flatDestination =>
        {
            var columnTotal = 0.0f;
            for (int flatOrigin = 0; flatOrigin < production.Count; flatOrigin++)
            {
                columnTotal += ret.Data[flatOrigin * columnCount + flatDestination];
            }
            columnTotals.Span[flatDestination] = columnTotal;
        });
    }

    private bool CheckBalanced(Vector flatAttractions, Vector flatAttractionStar, float epsilon, Span<float> columnTotals)
    {
        VectorHelper.Divide(columnTotals, flatAttractions.Data, columnTotals);
        VectorHelper.Multiply(flatAttractionStar.Data, flatAttractionStar.Data, columnTotals);
        VectorHelper.ReplaceIfNotFinite(flatAttractionStar.Data, 1.0f);
        return VectorHelper.AreBoundedBy(columnTotals, 1.0f, epsilon);
    }

    private int[] CreateGroupIndexes(Categories categories, CategoryMap? aggregationMap, out int groupCount)
    {
        var groupIndexes = new int[categories.Count];
        if (aggregationMap is null)
        {
            groupCount = 1;
            return groupIndexes;
        }

        if (aggregationMap is null || aggregationMap.Base != categories)
        {
            throw new XTMFRuntimeException(this, "The spatial aggregation map must use the production and attraction categories as its base.");
        }

        Dictionary<CategoryIndex, CategoryIndex> categoryToGroup;
        try
        {
            categoryToGroup = aggregationMap.CreateIndex();
        }
        catch (ArgumentException exception)
        {
            throw new XTMFRuntimeException(this, "The spatial aggregation map must assign each model category to exactly one group.", exception);
        }

        if (categoryToGroup.Count != categories.Count)
        {
            throw new XTMFRuntimeException(this, "The spatial aggregation map must assign each model category to exactly one group.");
        }

        for (int i = 0; i < groupIndexes.Length; i++)
        {
            if (!categoryToGroup.TryGetValue(i, out var groupIndex))
            {
                throw new XTMFRuntimeException(this, $"The spatial aggregation map does not include model category at flat index {i}.");
            }
            groupIndexes[i] = groupIndex;
        }
        groupCount = aggregationMap.Destination.Count;
        return groupIndexes;
    }

    private static float ScaleForTotals(float targetTotal, float currentTotal)
    {
        var scale = targetTotal / currentTotal;
        return float.IsFinite(scale) ? scale : 0.0f;
    }

    private void ApplyInputBalance(ref Vector production, ref Vector attraction, Balance balance,
        int[] groupIndexes, int groupCount)
    {
        if (balance == Balance.NoBalancing)
        {
            return;
        }

        var productionTotals = new float[groupCount];
        var attractionTotals = new float[groupCount];
        var flatProduction = production.Data;
        var flatAttraction = attraction.Data;
        for (int i = 0; i < groupIndexes.Length; i++)
        {
            var group = groupIndexes[i];
            productionTotals[group] += flatProduction[i];
            attractionTotals[group] += flatAttraction[i];
        }

        switch (balance)
        {
            case Balance.MatchToProduction:
                var matchedAttraction = new Vector(attraction);
                var matchedAttractionData = matchedAttraction.Data;
                for (int i = 0; i < groupIndexes.Length; i++)
                {
                    var group = groupIndexes[i];
                    matchedAttractionData[i] = flatAttraction[i] *
                        ScaleForTotals(productionTotals[group], attractionTotals[group]);
                }
                attraction = matchedAttraction;
                break;

            case Balance.MatchToAttraction:
                var matchedProduction = new Vector(production);
                var matchedProductionData = matchedProduction.Data;
                for (int i = 0; i < groupIndexes.Length; i++)
                {
                    var group = groupIndexes[i];
                    matchedProductionData[i] = flatProduction[i] *
                        ScaleForTotals(attractionTotals[group], productionTotals[group]);
                }
                production = matchedProduction;
                break;

            case Balance.AverageProductionAttraction:
                var averagedProduction = new Vector(production);
                var averagedAttraction = new Vector(attraction);
                var averagedProductionData = averagedProduction.Data;
                var averagedAttractionData = averagedAttraction.Data;
                for (int i = 0; i < groupIndexes.Length; i++)
                {
                    var group = groupIndexes[i];
                    var averageTotal = productionTotals[group] * 0.5f + attractionTotals[group] * 0.5f;
                    averagedProductionData[i] = flatProduction[i] *
                        ScaleForTotals(averageTotal, productionTotals[group]);
                    averagedAttractionData[i] = flatAttraction[i] *
                        ScaleForTotals(averageTotal, attractionTotals[group]);
                }
                production = averagedProduction;
                attraction = averagedAttraction;
                break;

            default:
                throw new XTMFRuntimeException(this, $"Unknown production-attraction balancing value: {balance}.");
        }
    }

    public override Matrix Invoke()
    {
        var production = Production.Invoke();
        var attraction = Attraction.Invoke();
        var friction = Friction.Invoke();
        var maxIterations = MaxIterations.Invoke();
        var maxError = MaxError.Invoke();
        var balance = BalanceFunction?.Invoke() ?? Balance.MatchToProduction;
        if (production.Categories != attraction.Categories)
        {
            throw new XTMFRuntimeException(this, "The production and attraction are not of the same type.");
        }
        if (production.Categories != friction.RowCategories || attraction.Categories != friction.ColumnCategories)
        {
            throw new XTMFRuntimeException(this, "The production and friction are not of the same type.");
        }

        var aggregationMap = SpatialAggregationMap?.Invoke();
        var groupIndexes = CreateGroupIndexes(production.Categories, aggregationMap, out var groupCount);
        ApplyInputBalance(ref production, ref attraction, balance, groupIndexes, groupCount);

        using var attractionStar = new Vector(attraction, MemoryPool<float>.Shared);
        SetToOne(attractionStar);
        var ret = new Matrix(friction, MemoryPool<float>.Shared);
        try
        {
            using var columnTotalsOwner = MemoryPool<float>.Shared.Rent(attraction.Data.Length);
            var columnTotals = columnTotalsOwner.Memory[..attraction.Data.Length];
            int iteration = 0;
            bool balanced;
            do
            {
                columnTotals.Span.Clear();
                Apply(ret, friction, production, attraction, attractionStar, columnTotals);
                balanced = CheckBalanced(attraction, attractionStar, maxError, columnTotals.Span);
                iteration++;
            } while (!balanced && iteration < maxIterations);
            return ret;
        }
        catch
        {
            ret.Dispose();
            throw;
        }
    }

    private static void SetToOne(Vector attractionStar)
    {
        attractionStar.Data.Fill(1.0f);
    }
}
