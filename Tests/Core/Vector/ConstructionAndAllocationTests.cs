using System.Numerics;
using BAVCL.Core.Exceptions;
using BAVCL.Core.Memory;
using BAVCL.Modules.Arithmetic;
using BAVCL.Modules.Generators;
using BAVCL.Tests.Helpers;
using BAVCL.Types;
using GPU = global::BAVCL.GPU;
using Vector3 = BAVCL.Geometric.Vector3;

namespace BAVCL.Tests.Core.VectorTests;

public sealed class ConstructionAndAllocationTests(GpuTestFixture fixture) : GpuTestBase(fixture)
{
	[Fact]
	public void Upload_Now_UploadsImmediately_AndSetsInSync()
	{
		Vector v = new([1f, 2f, 3f], upload: Upload.Now, gpu: Gpu);

		v.IsEmpty.Should().BeFalse();
		v.ID.Should().NotBe(0u);
		v.Residence.Should().Be(Residence.InSync);
		v.Pull().Should().Equal([1f, 2f, 3f]);
	}

	[Fact]
	public void Upload_Defer_StaysOnCpuUntilFirstGpuOp()
	{
		Vector v = new([1f, 2f, 3f], upload: Upload.Defer, gpu: Gpu);

		v.IsEmpty.Should().BeFalse();
		v.ID.Should().Be(0u);
		v.Residence.Should().Be(Residence.Cpu);
		v.RetrieveReadOnlySpan().ToArray().Should().Equal([1f, 2f, 3f]);
		v.ID.Should().Be(0u);

		// First GPU op uploads lazily
		float sum = v.SumX();
		sum.Should().BeApproximately(6f, 1e-5f);
		v.ID.Should().NotBe(0u);
	}

	[Fact]
	public void Init_Zeroed_ClearsDeviceBuffer_AcrossTypes()
	{
		Vector vf = new(16, init: Init.Zeroed, gpu: Gpu);
		VectorInt vi = new(16, init: Init.Zeroed, gpu: Gpu);
		VectorComplex64 vc = new(8, init: Init.Zeroed, gpu: Gpu);
		Vector3 v3 = new(9, Init.Zeroed, gpu: Gpu);

		vf.Residence.Should().Be(Residence.Gpu);
		vi.Residence.Should().Be(Residence.Gpu);
		vc.Residence.Should().Be(Residence.Gpu);
		v3.Residence.Should().Be(Residence.Gpu);

		vf.ToArray().Should().AllBeEquivalentTo(0f);
		vi.ToArray().Should().AllBeEquivalentTo(0);
		vc.ToArray().Should().AllBeEquivalentTo(Complex.Zero);
		v3.ToArray().Should().AllBeEquivalentTo(0f);
	}

	[Fact]
	public void Init_UnInit_AllocatesGpuBuffer_WithGpuResidence()
	{
		Vector vf = new(16, init: Init.UnInit, gpu: Gpu);
		VectorInt vi = new(16, init: Init.UnInit, gpu: Gpu);
		VectorComplex64 vc = new(8, init: Init.UnInit, gpu: Gpu);

		vf.Residence.Should().Be(Residence.Gpu);
		vf.ID.Should().NotBe(0u);
		vi.Residence.Should().Be(Residence.Gpu);
		vi.ID.Should().NotBe(0u);
		vc.Residence.Should().Be(Residence.Gpu);
		vc.ID.Should().NotBe(0u);
	}

	[Fact]
	public void DefaultGpu_UsedWhenGpuArgumentOmitted()
	{
		Vector vf = new([1f, 2f]);
		VectorInt vi = new([1, 2]);
		VectorComplex64 vc = new([new Complex(1, 2)]);
		Vector3 v3 = new([1f, 2f, 3f]);
		Mask mask = new([true, false]);

		vf.Gpu.Should().BeSameAs(GPUManager.Default);
		vi.Gpu.Should().BeSameAs(GPUManager.Default);
		vc.Gpu.Should().BeSameAs(GPUManager.Default);
		v3.Gpu.Should().BeSameAs(GPUManager.Default);
		mask.Gpu.Should().BeSameAs(GPUManager.Default);
	}

	[Fact]
	public void EmptyShell_StartsEmpty_AndGuardsOperations()
	{
		Vector v = new(Gpu);

		v.IsEmpty.Should().BeTrue();
		v.ID.Should().Be(0u);
		v.Length.Should().Be(0);
		v.Residence.Should().Be(Residence.None);

		Action read = () => _ = v.ToArray();
		Action pull = () => _ = v.Pull();
		Action getBuffer = () => _ = v.GetBuffer();
		Action cpuScope = () => { using var _ = v.CpuScope(); };
		Action gpuScope = () => { using var _ = GpuScope.Begin(v); };

		read.Should().Throw<InvalidOperationException>();
		pull.Should().Throw<InvalidOperationException>();
		getBuffer.Should().Throw<InvalidOperationException>();
		cpuScope.Should().Throw<InvalidOperationException>();
		gpuScope.Should().Throw<InvalidOperationException>();
	}

	[Fact]
	public void Assign_FromEmpty_PopulatesDataLengthAndDeviceView()
	{
		Vector v = new(Gpu);
		v.Assign([10f, 20f, 30f, 40f], columns: 2, upload: Upload.Now);

		v.IsEmpty.Should().BeFalse();
		v.Length.Should().Be(4);
		v.Columns.Should().Be(2);
		v.Residence.Should().Be(Residence.InSync);
		v.ToArray().Should().Equal([10f, 20f, 30f, 40f]);

		v.Assign(6, columns: 3, init: Init.Zeroed);
		v.Length.Should().Be(6);
		v.Columns.Should().Be(3);
		v.Residence.Should().Be(Residence.Gpu);
		v.ToArray().Should().AllBeEquivalentTo(0f);

		Vector source = new([5f, 6f, 7f], gpu: Gpu);
		using (GpuScope.BeginReadOnly(source))
		{
			v.Assign(source.GetBuffer().View, columns: 0);
		}

		v.Length.Should().Be(3);
		v.Columns.Should().Be(0);
		v.ToArray().Should().Equal([5f, 6f, 7f]);
	}

	[Fact]
	public void Assign_OnMask_ResizesAndReplacesStorage()
	{
		Mask mask = new(Gpu);
		mask.IsEmpty.Should().BeTrue();

		mask.Assign([true, false, true, true], columns: 2, upload: Upload.Now);
		mask.IsEmpty.Should().BeFalse();
		mask.ElementCount.Should().Be(4);
		mask.Columns.Should().Be(2);
		mask.ToBoolArray().Should().Equal([true, false, true, true]);

		mask.Assign(6, columns: 3, upload: Upload.Defer);
		mask.ElementCount.Should().Be(6);
		mask.Columns.Should().Be(3);
		mask.Residence.Should().Be(Residence.Cpu);
		mask.ToBoolArray().Should().AllBeEquivalentTo(false);
	}

	[Fact]
	public void Mask_NonRectangularLayout_ThrowsMaskLayoutException()
	{
		Action construct = () => _ = new Mask(new bool[] { true, false, true }, columns: 2, upload: Upload.Defer, gpu: Gpu);
		Action assign = () => new Mask(Gpu).Assign(new bool[] { true, false, true }, columns: 2, upload: Upload.Defer);

		construct.Should().Throw<MaskLayoutException>().Which.ElementCount.Should().Be(3);
		assign.Should().Throw<MaskLayoutException>().Which.Columns.Should().Be(2);
	}

	[Fact]
	public void Assign_RepeatedReassignment_FreesPriorLruBufferWithoutLeak()
	{
		using var lruGpu = GPUManager.GetGPU(forceCPU: true);

		Vector v = new(lruGpu);
		v.Assign(new float[1024], upload: Upload.Now);
		uint previousId = v.ID;
		long baselineBytes = long.Parse(lruGpu.GetMemUsage());
		baselineBytes.Should().BeGreaterThan(0);

		for (int i = 0; i < 20; i++)
		{
			v.Assign(new float[1024], upload: Upload.Now);
			lruGpu.IsStored(previousId).Should().BeFalse();
			previousId = v.ID;
		}

		long.Parse(lruGpu.GetMemUsage()).Should().Be(baselineBytes);

		// Switching to Upload.Defer frees the GPU buffer completely
		v.Assign([1f, 2f], upload: Upload.Defer);
		v.ID.Should().Be(0u);
		lruGpu.IsStored(previousId).Should().BeFalse();
		long.Parse(lruGpu.GetMemUsage()).Should().Be(0);
	}

	[Fact]
	public void Assign_ThrowsWhilePinnedInGpuScope_OrOpenInCpuScope_OrPossessed()
	{
		Vector v = new([1f, 2f, 3f], gpu: Gpu);

		using (GpuScope.Begin(v))
		{
			Action whileGpuPinned = () => v.Assign([4f, 5f]);
			whileGpuPinned.Should().Throw<InvalidOperationException>();
		}

		using (v.CpuScope())
		{
			Action whileCpuScoped = () => v.Assign([4f, 5f]);
			whileCpuScoped.Should().Throw<InvalidOperationException>();
		}

		Vector empty = new(Gpu);
		using BufferEntity<float> entity = BufferPools.For(Gpu).Float.Rent(4);
		using (entity.Possess(empty))
		{
			Action whilePossessed = () => empty.Assign([1f, 2f]);
			whilePossessed.Should().Throw<InvalidOperationException>();
		}
	}

	[Fact]
	public void Assign_ValidationFailure_PreservesExistingData()
	{
		Vector v = new([1f, 2f, 3f], columns: 0, gpu: Gpu);
		uint originalId = v.ID;

		Action badColumns = () => v.Assign([9f, 8f], columns: -1);
		Action badLength = () => v.Assign(-1, columns: 0);

		badColumns.Should().Throw<ArgumentOutOfRangeException>();
		badLength.Should().Throw<ArgumentOutOfRangeException>();

		v.ID.Should().Be(originalId);
		v.ToArray().Should().Equal([1f, 2f, 3f]);
	}

	[Fact]
	public void Generators_SupportUploadDefer_AndOptionalGpu()
	{
		Vector z = Vector.Zeros(4, upload: Upload.Defer, gpu: Gpu);
		Vector o = Vector.Ones(4, upload: Upload.Defer, gpu: Gpu);
		Vector f = Vector.Fill(3.5f, 4, upload: Upload.Defer, gpu: Gpu);

		z.Residence.Should().Be(Residence.Cpu);
		o.Residence.Should().Be(Residence.Cpu);
		f.Residence.Should().Be(Residence.Cpu);
		z.ID.Should().Be(0u);
		o.ID.Should().Be(0u);
		f.ID.Should().Be(0u);

		Vector defaultGpuVec = Vector.Zeros(3);
		defaultGpuVec.Gpu.Should().BeSameAs(GPUManager.Default);
	}
}
