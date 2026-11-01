using BAVCL.Core.Exceptions;
using BAVCL.Modules.Fourier;

namespace BAVCL.Tests.Core.GPU;

[Collection("GpuSerial")]
public class FourierDomainLoadTests
{
	[Fact]
	public void FftX_WithoutFourierDomain_ThrowsKernelNotCompiledException()
	{
		global::BAVCL.GPU gpu = GPUManager.GetGPU();
		KernelModuleLoader.Load<float>(gpu, KernelWorkloads.Default);
		var vector = new Vector(gpu, [1f, 2f, 3f]);

		var act = () => vector.FftX();

		act.Should().Throw<KernelNotCompiledException>()
			.WithMessage("*fftRealFloat*");
	}
}
