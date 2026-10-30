namespace BAVCL.Benchmarks;

public class VectorFactoryBenchmarks
{
	GPU _gpu = null!;
	Vector _left = null!;
	Vector _right = null!;
	Vector _appendTarget = null!;
	Random _random = null!;

	[Params(BenchmarkSizes.Small, BenchmarkSizes.Typical, BenchmarkSizes.Large)]
	public int N { get; set; }

	[GlobalSetup]
	public void Setup()
	{
		_gpu = GPUManager.Default;
		_random = new Random(42);
		int half = Math.Max(1, N / 2);
		_left = new Vector(_gpu, Data(half), cache: true);
		_right = new Vector(_gpu, Data(half, half), cache: true);
		_appendTarget = new Vector(_gpu, Data(half), cache: true);
	}

	static float[] Data(int length, int offset = 0) =>
		Enumerable.Range(offset, length).Select(i => (float)i).ToArray();

	[Benchmark] public Vector Arange() => Vector.Arange(_gpu, 0f, N, 1f);
	[Benchmark] public Vector Linspace() => Vector.Linspace(_gpu, 0f, 1f, N);
	[Benchmark] public Vector Zeros() => Vector.Zeros(_gpu, N);
	[Benchmark] public Vector Fill() => Vector.Fill(_gpu, 3.14f, N);
	[Benchmark] public Vector Ones() => Vector.Ones(_gpu, N);
	[Benchmark] public Vector UniformRandomSeeded() => Vector.UniformRandom(_gpu, N, 0f, 1f, seed: 42);
	[Benchmark] public Vector UniformRandomNonDeterministic() => Vector.UniformRandom(_gpu, N, 0f, 1f);

	[Benchmark]
	public Vector HostArangeUpload() =>
		new Vector(_gpu, Data(N), cache: true);

	[Benchmark]
	public Vector HostUniformRandomUpload()
	{
		float[] values = new float[N];
		for (int i = 0; i < values.Length; i++)
			values[i] = (float)_random.NextDouble();
		return new Vector(_gpu, values, cache: true);
	}
	[Benchmark] public Vector Append() => Vector.Append(_left, _right);

	[Benchmark]
	public Vector AppendIP() => _appendTarget.AppendIP(_right);

	[IterationSetup(Target = nameof(AppendIP))]
	public void ResetAppendTarget()
	{
		int half = Math.Max(1, N / 2);
		_appendTarget = new Vector(_gpu, Data(half), cache: true);
	}

	[Benchmark] public Vector Merge() => Vector.Merge(_left, _right);
}
