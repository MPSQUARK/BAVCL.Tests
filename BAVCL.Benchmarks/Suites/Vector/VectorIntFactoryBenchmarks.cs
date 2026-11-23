namespace BAVCL.Benchmarks;

public class VectorIntFactoryBenchmarks
{
	GPU _gpu = null!;

	[Params(BenchmarkSizes.Small, BenchmarkSizes.Typical, BenchmarkSizes.Large)]
	public int N { get; set; }

	[GlobalSetup]
	public void Setup() => _gpu = GPUManager.Default;

	[Benchmark] public VectorInt Zeros() => VectorInt.ZerosX(_gpu, N);
	[Benchmark] public VectorInt Ones() => VectorInt.OnesX(_gpu, N);
	[Benchmark] public VectorInt Fill() => VectorInt.FillX(_gpu, 7, N);
	[Benchmark] public VectorInt UniformSeeded() =>
		VectorInt.RandomUniformX(_gpu, N, -100, 100, seed: 42);
	[Benchmark] public VectorInt UniformNonDeterministic() =>
		VectorInt.RandomUniformX(_gpu, N, -100, 100);
}
