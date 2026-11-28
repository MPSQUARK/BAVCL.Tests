using BAVCL.Core.Exceptions;

namespace BAVCL.Tests.Core.GPU;

[Collection("GpuSerial")]
public class SortingDomainLoadTests
{
	[Fact]
	public void SortAscXIP_Float_WithoutSortingDomain_ThrowsKernelNotCompiledException()
	{
		global::BAVCL.GPU gpu = GPUManager.GetGPU();
		KernelModuleLoader.Load<float>(gpu, KernelWorkloads.Default);
		var vector = new Vector([3f, 1f, 2f], gpu: gpu);

		var act = () => vector.SortAscXIP();

		act.Should().Throw<KernelNotCompiledException>()
			.WithMessage("*floatToSortableInt*");
	}

	[Fact]
	public void ArgsortAscX_Float_WithoutSortingDomain_ThrowsKernelNotCompiledException()
	{
		global::BAVCL.GPU gpu = GPUManager.GetGPU();
		KernelModuleLoader.Load<float>(gpu, KernelWorkloads.Default);
		var vector = new Vector([3f, 1f, 2f], gpu: gpu);

		var act = () => vector.ArgsortAscX();

		act.Should().Throw<KernelNotCompiledException>()
			.WithMessage("*floatToSortableInt*");
	}

	[Fact]
	public void SortAscXIP_2D_Int_WithoutSortingDomain_ThrowsKernelNotCompiledException()
	{
		global::BAVCL.GPU gpu = GPUManager.GetGPU();
		KernelModuleLoader.Load<int>(gpu, KernelWorkloads.Default);
		var vector = new VectorInt([3, 1, 2, 6, 5, 4], columns: 3, gpu: gpu);

		var act = () => vector.SortAscXIP();

		act.Should().Throw<KernelNotCompiledException>()
			.WithMessage("*segmentedSortIntAscIP*");
	}
}
