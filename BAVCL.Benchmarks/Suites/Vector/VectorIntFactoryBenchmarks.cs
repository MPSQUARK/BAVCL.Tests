namespace BAVCL.Benchmarks;

public class VectorIntFactoryBenchmarks
{
	GPU _gpu = null!;

	[Params(BenchmarkSizes.Small, BenchmarkSizes.Typical, BenchmarkSizes.Large)]
	public int N { get; set; }

	[GlobalSetup]
	public void Setup() => _gpu = GPUManager.Default;

	[Benchmark] public VectorInt Zeros() => VectorInt.ZerosX(N, gpu: _gpu);
	[Benchmark] public VectorInt Ones() => VectorInt.OnesX(N, gpu: _gpu);
	[Benchmark] public VectorInt Fill() => VectorInt.FillX(7, N, gpu: _gpu);
	[Benchmark] public VectorInt UniformSeeded() =>
		VectorInt.RandomUniformX(N, -100, 100, seed: 42, gpu: _gpu);
	[Benchmark] public VectorInt UniformNonDeterministic() =>
		VectorInt.RandomUniformX(N, -100, 100, gpu: _gpu);
}
