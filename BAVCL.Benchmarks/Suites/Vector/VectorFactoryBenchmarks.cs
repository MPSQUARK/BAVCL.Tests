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
		_left = new Vector(Data(half), upload: Upload.Now, gpu: _gpu);
		_right = new Vector(Data(half, half), upload: Upload.Now, gpu: _gpu);
		_appendTarget = new Vector(Data(half), upload: Upload.Now, gpu: _gpu);
	}

	static float[] Data(int length, int offset = 0) =>
		Enumerable.Range(offset, length).Select(i => (float)i).ToArray();

	[Benchmark] public Vector Arange() => Vector.ArangeX(0f, N, 1f, gpu: _gpu);
	[Benchmark] public Vector Linspace() => Vector.LinspaceX(0f, 1f, N, gpu: _gpu);
	[Benchmark] public Vector Zeros() => Vector.ZerosX(N, gpu: _gpu);
	[Benchmark] public Vector Fill() => Vector.FillX(3.14f, N, gpu: _gpu);
	[Benchmark] public Vector Ones() => Vector.OnesX(N, gpu: _gpu);
	[Benchmark] public Vector UniformSeeded() => Vector.RandomUniformX(N, 0f, 1f, seed: 42, gpu: _gpu);
	[Benchmark] public Vector UniformNonDeterministic() => Vector.RandomUniformX(N, 0f, 1f, gpu: _gpu);

	[Benchmark]
	public Vector HostArangeUpload() =>
		new Vector(Data(N), upload: Upload.Now, gpu: _gpu);

	[Benchmark]
	public Vector HostUniformUpload()
	{
		float[] values = new float[N];
		for (int i = 0; i < values.Length; i++)
			values[i] = (float)_random.NextDouble();
		return new Vector(values, upload: Upload.Now, gpu: _gpu);
	}
	[Benchmark] public Vector Append() => Vector.Append(_left, _right);

	[Benchmark]
	public Vector AppendIP() => _appendTarget.AppendIP(_right);

	[IterationSetup(Target = nameof(AppendIP))]
	public void ResetAppendTarget()
	{
		int half = Math.Max(1, N / 2);
		_appendTarget = new Vector(Data(half), upload: Upload.Now, gpu: _gpu);
	}

	[Benchmark] public Vector Merge() => Vector.Merge(_left, _right);
}
