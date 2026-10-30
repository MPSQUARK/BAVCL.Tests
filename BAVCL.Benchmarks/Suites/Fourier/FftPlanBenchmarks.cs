using BenchmarkDotNet.Attributes;
using BAVCL.Core.Fourier;
using BAVCL.Modules.Fourier;

namespace BAVCL.Benchmarks.Suites.Fourier;

[MemoryDiagnoser]
public class FftPlanBenchmarks
{
	private readonly FftComplex[] mixedRadixInput = CreateInput(1024);
	private readonly FftComplex[] bluesteinInput = CreateInput(1009);
	private FftPlan? mixedRadixPlan;
	private FftPlan? bluesteinPlan;
	private FftComplex[]? mixedRadixOutput;
	private FftComplex[]? bluesteinOutput;
	private Vector? publicInput;
	private FftResult? publicOutput;

	[GlobalSetup]
	public void Setup()
	{
		mixedRadixPlan = FftPlan.Create(mixedRadixInput.Length);
		bluesteinPlan = FftPlan.Create(bluesteinInput.Length);
		mixedRadixOutput = new FftComplex[mixedRadixInput.Length];
		bluesteinOutput = new FftComplex[bluesteinInput.Length];
		publicInput = new Vector(GPUManager.Default, CreateInput(1024).Select(value => value.Real).ToArray());
		publicOutput = publicInput.Fft();
	}

	[Benchmark]
	public void MixedRadixPlanConstruction() => FftPlan.Create(mixedRadixInput.Length);

	[Benchmark]
	public void BluesteinPlanConstruction() => FftPlan.Create(bluesteinInput.Length);

	[Benchmark]
	public void MixedRadixExecution() =>
		mixedRadixPlan!.Transform(mixedRadixInput, mixedRadixOutput!);

	[Benchmark]
	public void BluesteinExecution() =>
		bluesteinPlan!.Transform(bluesteinInput, bluesteinOutput!);

	[Benchmark]
	public void PublicRealFft() => publicOutput = publicInput!.Fft();

	[Benchmark]
	public void PublicRealIfft() => publicOutput!.Ifft();

	[Benchmark]
	public void MixedRadixOutputAllocation() =>
		GC.KeepAlive(new FftComplex[mixedRadixInput.Length]);

	[Benchmark]
	public void BluesteinOutputAllocation() =>
		GC.KeepAlive(new FftComplex[bluesteinInput.Length]);

	private static FftComplex[] CreateInput(int length) =>
		Enumerable.Range(0, length)
			.Select(index => new FftComplex(MathF.Sin(index), MathF.Cos(index * 0.13f)))
			.ToArray();
}
