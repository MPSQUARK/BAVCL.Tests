using BAVCL.Core.Exceptions;
using BAVCL.Core.Memory;
using BAVCL.Tests.Helpers;
using BAVCL.Types;

namespace BAVCL.Tests.Core.Memory;

public sealed class VesselPossessionTests(GpuTestFixture fixture) : GpuTestBase(fixture)
{
	[Fact]
	public void EmptyInstance_StartsEmpty()
	{
		Mask emptyMask = new(Gpu);
		VectorInt emptyInt = new(Gpu);
		Vector emptyFloat = new(Gpu);

		emptyMask.IsEmpty.Should().BeTrue();
		emptyMask.ID.Should().Be(0u);
		emptyMask.Residence.Should().Be(Residence.None);
		emptyMask.ElementCount.Should().Be(0);

		emptyInt.IsEmpty.Should().BeTrue();
		emptyInt.ID.Should().Be(0u);
		emptyInt.Residence.Should().Be(Residence.None);

		emptyFloat.IsEmpty.Should().BeTrue();
		emptyFloat.ID.Should().Be(0u);
		emptyFloat.Residence.Should().Be(Residence.None);
	}

	[Fact]
	public void Possess_SoulHasBufferId_Banish_RestoresEmpty()
	{
		BufferPool pool = BufferPools.For(Gpu);
		const int elementCount = 64;
		int wordCount = (elementCount + 31) / 32;

		using BufferEntity<int> entity = pool.Int.Rent(wordCount);
		Mask mask = new(Gpu);

		Mask soul;
		using (BufferEntity<int>.PossessionScope<Mask> possession = entity.Possess(mask, elementCount))
		{
			soul = possession.Soul;
			soul.Should().BeSameAs(mask);
			soul.IsEmpty.Should().BeFalse();
			soul.ID.Should().BeGreaterThan(0u);
			soul.ElementCount.Should().Be(elementCount);
		}

		soul.IsEmpty.Should().BeTrue();
		soul.ID.Should().Be(0u);
		soul.Residence.Should().Be(Residence.None);
		soul.ElementCount.Should().Be(0);
	}

	[Fact]
	public void Possess_VectorIntSoul_AllowsCpuWrite()
	{
		BufferPool pool = BufferPools.For(Gpu);

		using BufferEntity<int> entity = pool.Int.Rent(4);
		VectorInt target = new(Gpu);

		int[] values;
		using (var possession = entity.Possess(target))
		{
			using (possession.Soul.CpuScope(Upload.Now))
				possession.Soul.Value = [7, 8, 9, 10];

			values = possession.Soul.ToArray();
		}

		values.Should().Equal([7, 8, 9, 10]);
		target.IsEmpty.Should().BeTrue();
		target.ID.Should().Be(0u);
		target.Residence.Should().Be(Residence.None);
	}

	[Fact]
	public void Possess_ThenSecondPossessAfterBanish_Succeeds()
	{
		BufferPool pool = BufferPools.For(Gpu);

		using BufferEntity<int> entity = pool.Int.Rent(4);
		VectorInt target = new(Gpu);

		using (entity.Possess(target)) { }

		using (entity.Possess(target))
		{
			target.ID.Should().BeGreaterThan(0u);
			target.IsEmpty.Should().BeFalse();
		}

		target.IsEmpty.Should().BeTrue();
		target.ID.Should().Be(0u);
		target.Residence.Should().Be(Residence.None);
	}

	[Fact]
	public void Possess_WhileAlreadyPossessed_Throws()
	{
		BufferPool pool = BufferPools.For(Gpu);

		using BufferEntity<int> entity = pool.Int.Rent(4);
		VectorInt first = new(Gpu);
		VectorInt second = new(Gpu);

		using BufferEntity<int>.PossessionScope<VectorInt> outer = entity.Possess(first);

		Action act = () => entity.Possess(second);

		act.Should().Throw<EntityAlreadyPossessedException>();
	}

	[Fact]
	public void Possess_NonEmptyTarget_ThrowsInvalidOperation()
	{
		BufferPool pool = BufferPools.For(Gpu);
		Mask inhabitedMask = CreateMask(new bool[32]);
		VectorInt inhabitedInt = CreateVectorInt([1, 2, 3, 4]);

		using BufferEntity<int> entity = pool.Int.Rent(4);

		Action actMask = () => entity.Possess(inhabitedMask, 32);
		Action actInt = () => entity.Possess(inhabitedInt);

		actMask.Should().Throw<InvalidOperationException>();
		actInt.Should().Throw<InvalidOperationException>();
	}

	[Fact]
	public void Dispose_EntityWhilePossessed_Throws()
	{
		BufferPool pool = BufferPools.For(Gpu);

		BufferEntity<int> entity = pool.Int.Rent(4);
		VectorInt target = new(Gpu);
		BufferEntity<int>.PossessionScope<VectorInt> possession = entity.Possess(target);

		Action act = () => entity.Dispose();

		act.Should().Throw<EntityDisposeWhilePossessedException>();

		possession.Dispose();
		entity.Dispose();
	}

	[Fact]
	public void Possess_GpuMismatch_Throws()
	{
		using global::BAVCL.GPU otherGpu = GPUManager.GetGPU(forceCPU: true);
		if (ReferenceEquals(otherGpu, Gpu))
			return;

		BufferPool pool = BufferPools.For(Gpu);
		using BufferEntity<int> entity = pool.Int.Rent(4);
		Mask target = new(otherGpu);

		Action act = () => entity.Possess(target, 32);

		act.Should().Throw<GpuMismatchException>();
		target.IsEmpty.Should().BeTrue();
		target.ElementCount.Should().Be(0);
	}

	[Fact]
	public void Banish_IsIdempotent()
	{
		BufferPool pool = BufferPools.For(Gpu);

		using BufferEntity<int> entity = pool.Int.Rent(4);
		VectorInt target = new(Gpu);

		BufferEntity<int>.PossessionScope<VectorInt> possession = entity.Possess(target);
		possession.Dispose();
		possession.Dispose();

		target.IsEmpty.Should().BeTrue();
		target.ID.Should().Be(0u);
		target.Residence.Should().Be(Residence.None);
	}
}
