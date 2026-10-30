using BAVCL.Tests.Helpers;
using BAVCL.Core;

namespace BAVCL.Tests.Core.VectorTests;

public class GpuFactoryIssue56Tests(GpuTestFixture fixture) : GpuTestBase(fixture)
{
	[Fact]
	public void Factories_PreserveShapeAndHandleEmpty()
	{
		var vector = Vector.Fill(Gpu, 4f, 0, columns: 3);

		vector.Length.Should().Be(0);
		vector.Columns.Should().Be(3);
		vector.ToArray().Should().BeEmpty();
	}

	[Fact]
	public void FillFactories_UseGpuAndCpuFallbackWithCorrectValues()
	{
		Vector zeros = Vector.Zeros(Gpu, 8);
		Vector ones = Vector.Ones(Gpu, 8);
		Vector cpuOnes = Vector.Ones(Gpu, 8, cache: false);

		zeros.Residence.Should().Be(Residence.Gpu);
		ones.Residence.Should().Be(Residence.Gpu);
		zeros.ToArray().Should().Equal([0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f]);
		ones.ToArray().Should().Equal([1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f]);
		cpuOnes.Residence.Should().Be(Residence.Cpu);
		cpuOnes.ToArray().Should().Equal([1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f]);
	}

	[Fact]
	public void FillFactories_InPlaceResizeAndUpdateShape()
	{
		Vector vector = new(Gpu, [9f, 8f, 7f]);

		vector.FillIP(-2.5f, 6, columns: 2);

		vector.Columns.Should().Be(2);
		vector.Residence.Should().Be(Residence.InSync);
		vector.ToArray().Should().Equal([-2.5f, -2.5f, -2.5f, -2.5f, -2.5f, -2.5f]);
	}

	[Fact]
	public void Arange_DescendingAndNegativeInterval_MatchHalfOpenContract()
	{
		Vector descending = Vector.Arange(Gpu, 5f, 0f, 2f);
		Vector explicitDescending = Vector.Arange(Gpu, 5f, 0f, -2f);

		descending.ToArray().ShouldBeCloseTo([5f, 3f, 1f]);
		explicitDescending.ToArray().ShouldBeCloseTo([5f, 3f, 1f]);
	}

	[Fact]
	public void Linspace_OneStepReturnsStartAndIncludesEndpoint()
	{
		Vector one = Vector.Linspace(Gpu, 7f, 99f, 1);
		Vector many = Vector.Linspace(Gpu, 0f, 10f, 5, columns: 2);

		one.ToArray().ShouldBeCloseTo([7f]);
		many.ToArray().ShouldBeCloseTo([0f, 2.5f, 5f, 7.5f, 10f]);
		many.Columns.Should().Be(2);
	}

	[Fact]
	public void SequenceFactories_RejectInvalidIntervalsAndSteps()
	{
		Action zeroInterval = () => Vector.Arange(Gpu, 0f, 1f, 0f);
		Action zeroSteps = () => Vector.Linspace(Gpu, 0f, 1f, 0);

		zeroInterval.Should().Throw<ArgumentOutOfRangeException>();
		zeroSteps.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void UniformRandom_SeededGpuPathIsDeterministicAndHalfOpen()
	{
		Vector first = Vector.UniformRandom(Gpu, 256, -2f, 3f, seed: 1234);
		Vector second = Vector.UniformRandom(Gpu, 256, -2f, 3f, seed: 1234);

		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= -2f && value < 3f);
	}

	[Fact]
	public void UniformRandom_CpuFallbackHonorsSeedAndBounds()
	{
		Vector first = Vector.UniformRandom(Gpu, 32, 2f, 4f, seed: 42, cache: false);
		Vector second = Vector.UniformRandom(Gpu, 32, 2f, 4f, seed: 42, cache: false);

		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= 2f && value < 4f);
	}

	[Fact]
	public void UniformRandom_ExtremeFiniteBoundsRemainFiniteAndInRange()
	{
		Vector vector = Vector.UniformRandom(Gpu, 256, -float.MaxValue, float.MaxValue, seed: 7);
		Vector cpuVector = Vector.UniformRandom(
			Gpu, 256, -float.MaxValue, float.MaxValue, seed: 7, cache: false);

		vector.ToArray().Should().OnlyContain(value =>
			float.IsFinite(value) && value >= -float.MaxValue && value < float.MaxValue);
		cpuVector.ToArray().Should().OnlyContain(value =>
			float.IsFinite(value) && value >= -float.MaxValue && value < float.MaxValue);
	}

	[Fact]
	public void Factories_RejectInvalidRandomBounds()
	{
		Action equal = () => Vector.UniformRandom(Gpu, 1, 2f, 2f, seed: 1);
		Action reversed = () => Vector.UniformRandom(Gpu, 1, 3f, 2f, seed: 1);

		equal.Should().Throw<ArgumentOutOfRangeException>();
		reversed.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void GpuFactories_LeaveResultDeviceResidentUntilRead()
	{
		Vector vector = Vector.Fill(Gpu, 3f, 64);

		vector.Residence.Should().Be(Residence.Gpu);
		vector.LiveCount.Should().Be(0);
	}
}
