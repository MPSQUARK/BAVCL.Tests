using System.Numerics;

namespace BAVCL.Tests.Helpers;

public sealed class GpuTestFixture
{
    public GPU Gpu { get; } = GPUManager.Default;

    public GpuTestFixture()
    {
        KernelModuleLoader.Load<float>(Gpu, KernelDomain.Geometry);
        KernelModuleLoader.Load<int>(Gpu, KernelWorkloads.Default);
        KernelModuleLoader.Load<float>(Gpu, KernelWorkloads.Sorting);
        KernelModuleLoader.Load<int>(Gpu, KernelWorkloads.Sorting);
        KernelModuleLoader.Load<float>(Gpu, KernelWorkloads.Statistics);
        KernelModuleLoader.Load<int>(Gpu, KernelWorkloads.Statistics);
        KernelModuleLoader.Load<float>(Gpu, KernelWorkloads.Generators);
        KernelModuleLoader.Load<int>(Gpu, KernelWorkloads.Generators);
        KernelModuleLoader.Load<Complex>(Gpu, KernelDomain.Arithmetic, KernelDomain.Mask, KernelDomain.Sorting);
        KernelModuleLoader.Load<float>(Gpu, KernelWorkloads.Fourier);
        KernelModuleLoader.Load<int>(Gpu, KernelWorkloads.Fourier);
    }
}
