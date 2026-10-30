namespace BAVCL.Benchmarks;

public class VectorIntFactoryBenchmarks
{
	GPU _gpu = null!;

	[Params(BenchmarkSizes.Small, BenchmarkSizes.Typical, BenchmarkSizes.Large)]
	public int N { get; set; }

	[GlobalSetup]
	public void Setup() => _gpu = GPUManager.Default;

	[Benchmark] public VectorInt Zeros() => VectorInt.Zeros(_gpu, N);
	[Benchmark] public VectorInt Ones() => VectorInt.Ones(_gpu, N);
	[Benchmark] public VectorInt Fill() => VectorInt.Fill(_gpu, 7, N);
	[Benchmark] public VectorInt Arange() => VectorInt.Arange(_gpu, 0, N, 1);
	[Benchmark] public VectorInt Linspace() => VectorInt.Linspace(_gpu, 0, N, N);
	[Benchmark] public VectorInt UniformRandomSeeded() =>
		VectorInt.UniformRandom(_gpu, N, -100, 100, seed: 42);
	[Benchmark] public VectorInt UniformRandomNonDeterministic() =>
		VectorInt.UniformRandom(_gpu, N, -100, 100);
}
