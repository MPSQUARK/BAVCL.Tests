using BAVCL.Tests.Helpers;
using BAVCL.Core;

namespace BAVCL.Tests.Core.VectorTests;

public class GpuFactoryIssue56Tests(GpuTestFixture fixture) : GpuTestBase(fixture)
{
	[Fact]
	public void Factories_PreserveShapeAndRejectEmpty()
	{
		var vector = Vector.FillX(Gpu, 4f, 3, columns: 3);

		vector.Length.Should().Be(3);
		vector.Columns.Should().Be(3);
		Action empty = () => Vector.FillX(Gpu, 4f, 0, columns: 3);
		empty.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void FillFactories_UseGpuWithCorrectValues()
	{
		Vector zeros = Vector.ZerosX(Gpu, 8);
		Vector ones = Vector.OnesX(Gpu, 8);

		zeros.Residence.Should().Be(Residence.Gpu);
		ones.Residence.Should().Be(Residence.Gpu);
		zeros.ToArray().Should().Equal([0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f]);
		ones.ToArray().Should().Equal([1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f]);
	}

	[Fact]
	public void FillFactories_InPlacePreservesShape()
	{
		Vector vector = new(Gpu, [9f, 8f, 7f]);

		vector.FillIP(-2.5f);

		vector.Columns.Should().Be(0);
		vector.Residence.Should().Be(Residence.InSync);
		vector.ToArray().Should().Equal([-2.5f, -2.5f, -2.5f]);
	}

	[Fact]
	public void Arange_DescendingAndNegativeInterval_MatchHalfOpenContract()
	{
		Vector descending = Vector.ArangeX(Gpu, 5f, 0f, 2f);
		Vector explicitDescending = Vector.ArangeX(Gpu, 5f, 0f, -2f);

		descending.Residence.Should().Be(Residence.Gpu);
		explicitDescending.Residence.Should().Be(Residence.Gpu);
		descending.ToArray().ShouldBeCloseTo([5f, 3f, 1f]);
		explicitDescending.ToArray().ShouldBeCloseTo([5f, 3f, 1f]);
	}

	[Fact]
	public void Linspace_OneStepReturnsStartAndIncludesEndpoint()
	{
		Vector one = Vector.LinspaceX(Gpu, 7f, 99f, 1);
		Vector many = Vector.LinspaceX(Gpu, 0f, 10f, 5, columns: 2);

		one.Residence.Should().Be(Residence.InSync);
		many.Residence.Should().Be(Residence.Gpu);
		one.ToArray().ShouldBeCloseTo([7f]);
		many.ToArray().ShouldBeCloseTo([0f, 2.5f, 5f, 7.5f, 10f]);
		many.Columns.Should().Be(2);
	}

	[Fact]
	public void SequenceFactories_RejectZeroIntervalAndZeroSteps()
	{
		Action zeroInterval = () => Vector.ArangeX(Gpu, 0f, 1f, 0f);
		Action zeroSteps = () => Vector.LinspaceX(Gpu, 0f, 1f, 0);

		zeroInterval.Should().Throw<ArgumentOutOfRangeException>();
		zeroSteps.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void SequenceFactories_RejectNegativeSteps()
	{
		Action negativeSteps = () => Vector.LinspaceX(Gpu, 0f, 1f, -1);

		negativeSteps.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void RandomUniform_SeededGpuPathIsDeterministicAndHalfOpen()
	{
		Vector first = Vector.RandomUniformX(Gpu, 256, -2f, 3f, seed: 1234);
		Vector second = Vector.RandomUniformX(Gpu, 256, -2f, 3f, seed: 1234);

		first.Residence.Should().Be(Residence.Gpu);
		second.Residence.Should().Be(Residence.Gpu);
		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= -2f && value < 3f);
	}

	[Fact]
	public void RandomUniform_SeededGpuPathHonorsSeedAndBounds()
	{
		Vector first = Vector.RandomUniformX(Gpu, 32, 2f, 4f, seed: 42);
		Vector second = Vector.RandomUniformX(Gpu, 32, 2f, 4f, seed: 42);

		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= 2f && value < 4f);
	}

	[Fact]
	public void RandomUniform_ExtremeFiniteBoundsRemainFiniteAndInRange()
	{
		Vector vector = Vector.RandomUniformX(Gpu, 256, -float.MaxValue, float.MaxValue, seed: 7);

		vector.ToArray().Should().OnlyContain(value =>
			float.IsFinite(value) && value >= -float.MaxValue && value < float.MaxValue);
	}

	[Fact]
	public void Factories_RejectInvalidRandomBounds()
	{
		Action equal = () => Vector.RandomUniformX(Gpu, 1, 2f, 2f, seed: 1);
		Action reversed = () => Vector.RandomUniformX(Gpu, 1, 3f, 2f, seed: 1);

		equal.Should().Throw<ArgumentOutOfRangeException>();
		reversed.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void GpuFactories_LeaveResultDeviceResidentUntilRead()
	{
		Vector vector = Vector.FillX(Gpu, 3f, 64);

		vector.Residence.Should().Be(Residence.Gpu);
		vector.LiveCount.Should().Be(0);
	}
}
