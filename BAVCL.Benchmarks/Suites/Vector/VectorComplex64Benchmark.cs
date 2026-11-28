using System.Numerics;
using BenchmarkDotNet.Attributes;
using BAVCL.Modules.Sorting;

namespace BAVCL.Benchmarks;

/// <summary>CPU baseline for Complex vector operations and structural workloads.</summary>
[MemoryDiagnoser]
public class VectorComplex64Benchmark
{
	static readonly GPU Gpu = GPUManager.Default;
	VectorComplex64 _vector = null!;
	Mask _mask = null!;

	[Params(1_024, 16_384)]
	public int N { get; set; }

	[GlobalSetup]
	public void Setup()
	{
		KernelModuleLoader.Load<Complex>(Gpu, KernelDomain.Arithmetic, KernelDomain.Mask, KernelDomain.Sorting);
		var values = new Complex[N];
		bool[] selected = new bool[N];
		for (int i = 0; i < N; i++)
		{
			values[i] = new Complex(i % 31 - 15, i % 17 - 8);
			selected[i] = (i & 1) == 0;
		}
		_vector = new VectorComplex64(Gpu, values);
		_mask = new Mask(Gpu, selected);
	}

	[Benchmark(Baseline = true)]
	public VectorComplex64 CpuSystemNumericsMultiply() => _vector * new Complex(1.25, -0.5);

	[Benchmark]
	public VectorComplex64 CpuSystemNumericsExp() => _vector.Exp();

	[Benchmark]
	public VectorComplex64 GpuMultiply() => _vector.MultiplyX(new Complex(1.25, -0.5));

	[Benchmark]
	public VectorComplex64 GpuFiltering() => _vector.FilterX(_mask);

	[Benchmark]
	public VectorComplex64 GpuMagnitudeSort() => _vector.SortX(ComplexSortMode.Magnitude);

	[Benchmark]
	public VectorComplex64 CpuMagnitudeSort() => _vector.Sort(ComplexSortMode.Magnitude);
}
