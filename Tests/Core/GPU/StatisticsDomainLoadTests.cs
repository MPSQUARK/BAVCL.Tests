using BAVCL.Core.Exceptions;
using BAVCL.Modules.Arithmetic;
using BAVCL.Tests.Helpers;

namespace BAVCL.Tests.Core.GPU;

[Collection("GpuSerial")]
public class StatisticsDomainLoadTests
{
    [Fact]
    public void SumX_WithoutStatisticsDomain_ThrowsKernelNotCompiledException()
    {
        global::BAVCL.GPU gpu = GPUManager.GetGPU();
        KernelModuleLoader.Load<float>(gpu, KernelWorkloads.Default);
        var vector = new Vector([1f, 2f, 3f], gpu: gpu);

        var act = () => vector.SumX();

        act.Should().Throw<KernelNotCompiledException>()
            .WithMessage("*sumReduceFloatGroupedCompensated*");
    }

    [Fact]
    public void SumX_SmallN_WithoutStatisticsDomain_ThrowsGroupedCompensatedKernel()
    {
        global::BAVCL.GPU gpu = GPUManager.GetGPU();
        KernelModuleLoader.Load<float>(gpu, KernelWorkloads.Default);
        var vector = new Vector([1f, 2f, 3f], gpu: gpu);

        var act = () => vector.SumX();

        act.Should().Throw<KernelNotCompiledException>()
            .WithMessage("*sumReduceFloatGroupedCompensated*");
    }

    [Fact]
    public void DotX_WithoutStatisticsDomain_ThrowsKernelNotCompiledException()
    {
        global::BAVCL.GPU gpu = GPUManager.GetGPU();
        KernelModuleLoader.Load<float>(gpu, KernelWorkloads.Default);
        var left = new Vector([1f, 2f, 3f], gpu: gpu);
        var right = new Vector([4f, 5f, 6f], gpu: gpu);

        var act = () => left.DotX(right);

        act.Should().Throw<KernelNotCompiledException>()
            .WithMessage("*dotReduceFloatGroupedCompensated*");
    }
}
