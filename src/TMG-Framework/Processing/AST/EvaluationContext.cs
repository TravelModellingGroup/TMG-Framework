using System.Buffers;

namespace TMG.Frameworks.Data.Processing.AST;

/// <summary>
/// Owns intermediate buffers for one evaluation. Inputs remain borrowed and the final result
/// is detached before disposal. Released buffers can be leased by other parallel branches.
/// </summary>
internal sealed class EvaluationContext : IDisposable
{
    private readonly Lock _sync = new();
    private readonly MemoryPool<float> _pool;
    private readonly HashSet<IDisposable> _owned = [with(ReferenceEqualityComparer.Instance)];
    private readonly HashSet<IDisposable> _active = [with(ReferenceEqualityComparer.Instance)];
    private readonly List<Matrix> _matrices = [];
    private readonly List<Vector> _vectors = [];
    private bool _disposed;

    internal EvaluationContext(MemoryPool<float>? pool = null)
    {
        _pool = pool ?? MemoryPool<float>.Shared;
    }

    internal Matrix RentMatrix(Matrix shape) => RentMatrix(shape.RowCategories, shape.ColumnCategories);

    internal Matrix RentMatrix(Vector shape) => RentMatrix(shape.Categories, shape.Categories);

    internal Matrix RentMatrix(Categories rows, Categories columns)
    {
        Matrix? result = null;
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            for (int i = 0; i < _matrices.Count; i++)
            {
                var candidate = _matrices[i];
                if (candidate.RowCategories == rows && candidate.ColumnCategories == columns)
                {
                    result = candidate;
                    _matrices.RemoveAt(i);
                    _active.Add(result);
                    break;
                }
            }
        }
        if (result is not null)
        {
            result.Data.Clear();
            return result;
        }
        result = new Matrix(rows, columns, _pool);
        lock (_sync)
        {
            _owned.Add(result);
            _active.Add(result);
        }
        return result;
    }

    internal Vector RentVector(Vector shape) => RentVector(shape.Categories);

    internal Vector RentVector(Categories categories)
    {
        Vector? result = null;
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            for (int i = 0; i < _vectors.Count; i++)
            {
                var candidate = _vectors[i];
                if (candidate.Categories == categories)
                {
                    result = candidate;
                    _vectors.RemoveAt(i);
                    _active.Add(result);
                    break;
                }
            }
        }
        if (result is not null)
        {
            result.Data.Clear();
            return result;
        }
        result = new Vector(categories, _pool);
        lock (_sync)
        {
            _owned.Add(result);
            _active.Add(result);
        }
        return result;
    }

    internal void ReleaseOperands(ComputationResult? retained, ReadOnlySpan<ComputationResult?> operands)
    {
        var retainedBuffer = GetBuffer(retained);
        lock (_sync)
        {
            foreach (var operand in operands)
            {
                var buffer = GetBuffer(operand);
                if (buffer is not null && !ReferenceEquals(buffer, retainedBuffer))
                {
                    Release(buffer);
                }
            }
        }
    }

    internal void ReleaseScratch(Vector vector)
    {
        lock (_sync)
        {
            Release(vector);
        }
    }

    private void Release(IDisposable buffer)
    {
        if (!_active.Remove(buffer))
        {
            return;
        }
        if (buffer is Matrix matrix)
        {
            _matrices.Add(matrix);
        }
        else if (buffer is Vector vector)
        {
            _vectors.Add(vector);
        }
    }

    internal void Detach(ComputationResult result)
    {
        var buffer = GetBuffer(result);
        if (buffer is null)
        {
            return;
        }
        lock (_sync)
        {
            _owned.Remove(buffer);
            _active.Remove(buffer);
        }
    }

    private static IDisposable? GetBuffer(ComputationResult? result)
    {
        if (result is null)
        {
            return null;
        }
        return result.IsOdResult ? result.OdData : result.IsVectorResult ? result.VectorData : null;
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            foreach (var buffer in _owned)
            {
                buffer.Dispose();
            }
            _owned.Clear();
            _active.Clear();
            _matrices.Clear();
            _vectors.Clear();
        }
    }
}
