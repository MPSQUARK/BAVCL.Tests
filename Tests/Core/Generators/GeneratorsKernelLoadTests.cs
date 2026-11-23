using BAVCL.Core.Exceptions;
using BAVCL.Core;

namespace BAVCL.Tests.Core.GeneratorsTests;

public class GeneratorsKernelLoadTests
{
	[Fact]
	public void ArangeX_WithoutGeneratorsModule_ThrowsKernelNotCompiled()
	{
		using global::BAVCL.GPU gpu = GPUManager.GetGPU<LRU>(forceCPU: true);

		Action act = () => Vector.ArangeX(gpu, 0f, 4f, 1f);

		act.Should().Throw<KernelNotCompiledException>()
			.WithMessage("*fillSequence*");
	}

	[Fact]
	public void RandomUniformX_WithoutGeneratorsModule_ThrowsKernelNotCompiled()
	{
		using global::BAVCL.GPU gpu = GPUManager.GetGPU<LRU>(forceCPU: true);

		Action act = () => Vector.RandomUniformX(gpu, 4, 0f, 1f, seed: 1);

		act.Should().Throw<KernelNotCompiledException>()
			.WithMessage("*scaleUniform*");
	}

	[Fact]
	public void ZerosX_NeedsNoGeneratorsModule()
	{
		using global::BAVCL.GPU gpu = GPUManager.GetGPU<LRU>(forceCPU: true);

		Vector.ZerosX(gpu, 4).ToArray().Should().Equal(new float[4]);
	}

	[Fact]
	public void RandomX_NeedsNoGeneratorsModule()
	{
		using global::BAVCL.GPU gpu = GPUManager.GetGPU<LRU>(forceCPU: true);

		Vector.RandomX(gpu, 4, seed: 1).Length.Should().Be(4);
	}

	[Fact]
	public void ArangeX_AfterLoadingGeneratorsDomain_Succeeds()
	{
		using global::BAVCL.GPU gpu = GPUManager.GetGPU<LRU>(forceCPU: true);
		KernelModuleLoader.Load<float>(gpu, KernelWorkloads.Generators);

		Vector.ArangeX(gpu, 0f, 4f, 1f).ToArray().Should().Equal([0f, 1f, 2f, 3f]);
	}

	[Fact]
	public void VectorIntRandomUniformX_WithoutIntGeneratorsModule_ThrowsKernelNotCompiled()
	{
		using global::BAVCL.GPU gpu = GPUManager.GetGPU<LRU>(forceCPU: true);
		KernelModuleLoader.Load<float>(gpu, KernelWorkloads.Generators);

		Action act = () => VectorInt.RandomUniformX(gpu, 4, 0, 5, seed: 1);

		act.Should().Throw<KernelNotCompiledException>()
			.WithMessage("*scaleUniformInt*");
	}

	[Fact]
	public void RandomNormalX_WithoutGeneratorsModule_ThrowsKernelNotCompiled()
	{
		using global::BAVCL.GPU gpu = GPUManager.GetGPU<LRU>(forceCPU: true);

		Action act = () => Vector.RandomNormalX(gpu, 4, seed: 1);

		act.Should().Throw<KernelNotCompiledException>()
			.WithMessage("*normalScale*");
	}
}
