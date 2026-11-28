namespace BAVCL.Benchmarks;

public class VectorStructuralBenchmarks
{
	GPU _gpu = null!;
	Vector _vector = null!;
	Vector _matrix = null!;

	[Params(BenchmarkSizes.Small, BenchmarkSizes.Typical, BenchmarkSizes.Large)]
	public int N { get; set; }

	[GlobalSetup]
	public void Setup()
	{
		_gpu = GPUManager.Default;
		_vector = new Vector(Enumerable.Range(0, N).Select(i => (float)i).ToArray(), upload: Upload.Now, gpu: _gpu);

		int side = Math.Max(2, (int)Math.Sqrt(N));
		int matrixLength = side * side;
		_matrix = new Vector(Enumerable.Range(0, matrixLength).Select(i => (float)i).ToArray(), columns: side, upload: Upload.Now, gpu: _gpu);
	}

	[Benchmark] public Vector TransposeX() => Vector.TransposeX(_matrix);
	[Benchmark] public float Dot() => Vector.Dot(_vector, _vector);
	[Benchmark] public Vector Concat() => Vector.Concat(_vector, _vector);
}
