using BAVCL.Tests.Helpers;
using BAVCL.Core;

namespace BAVCL.Tests.Core.VectorTests;

public class GpuFactoryIssue56Tests(GpuTestFixture fixture) : GpuTestBase(fixture)
{
	[Fact]
	public void Factories_PreserveShapeAndRejectEmpty()
	{
		var vector = Vector.FillX(4f, 3, columns: 3, gpu: Gpu);

		vector.Length.Should().Be(3);
		vector.Columns.Should().Be(3);
		Action empty = () => Vector.FillX(4f, 0, columns: 3, gpu: Gpu);
		empty.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void FillFactories_UseGpuWithCorrectValues()
	{
		Vector zeros = Vector.ZerosX(8, gpu: Gpu);
		Vector ones = Vector.OnesX(8, gpu: Gpu);

		zeros.Residence.Should().Be(Residence.Gpu);
		ones.Residence.Should().Be(Residence.Gpu);
		zeros.ToArray().Should().Equal([0f, 0f, 0f, 0f, 0f, 0f, 0f, 0f]);
		ones.ToArray().Should().Equal([1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f]);
	}

	[Fact]
	public void FillFactories_InPlacePreservesShape()
	{
		Vector vector = new([9f, 8f, 7f], gpu: Gpu);

		vector.FillIP(-2.5f);

		vector.Columns.Should().Be(0);
		vector.Residence.Should().Be(Residence.InSync);
		vector.ToArray().Should().Equal([-2.5f, -2.5f, -2.5f]);
	}

	[Fact]
	public void Arange_DescendingAndNegativeInterval_MatchHalfOpenContract()
	{
		Vector descending = Vector.ArangeX(5f, 0f, 2f, gpu: Gpu);
		Vector explicitDescending = Vector.ArangeX(5f, 0f, -2f, gpu: Gpu);

		descending.Residence.Should().Be(Residence.Gpu);
		explicitDescending.Residence.Should().Be(Residence.Gpu);
		descending.ToArray().ShouldBeCloseTo([5f, 3f, 1f]);
		explicitDescending.ToArray().ShouldBeCloseTo([5f, 3f, 1f]);
	}

	[Fact]
	public void Linspace_OneStepReturnsStartAndIncludesEndpoint()
	{
		Vector one = Vector.LinspaceX(7f, 99f, 1, gpu: Gpu);
		Vector many = Vector.LinspaceX(0f, 10f, 5, columns: 2, gpu: Gpu);

		one.Residence.Should().Be(Residence.InSync);
		many.Residence.Should().Be(Residence.Gpu);
		one.ToArray().ShouldBeCloseTo([7f]);
		many.ToArray().ShouldBeCloseTo([0f, 2.5f, 5f, 7.5f, 10f]);
		many.Columns.Should().Be(2);
	}

	[Fact]
	public void SequenceFactories_RejectZeroIntervalAndZeroSteps()
	{
		Action zeroInterval = () => Vector.ArangeX(0f, 1f, 0f, gpu: Gpu);
		Action zeroSteps = () => Vector.LinspaceX(0f, 1f, 0, gpu: Gpu);

		zeroInterval.Should().Throw<ArgumentOutOfRangeException>();
		zeroSteps.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void SequenceFactories_RejectNegativeSteps()
	{
		Action negativeSteps = () => Vector.LinspaceX(0f, 1f, -1, gpu: Gpu);

		negativeSteps.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void RandomUniform_SeededGpuPathIsDeterministicAndHalfOpen()
	{
		Vector first = Vector.RandomUniformX(256, -2f, 3f, seed: 1234, gpu: Gpu);
		Vector second = Vector.RandomUniformX(256, -2f, 3f, seed: 1234, gpu: Gpu);

		first.Residence.Should().Be(Residence.Gpu);
		second.Residence.Should().Be(Residence.Gpu);
		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= -2f && value < 3f);
	}

	[Fact]
	public void RandomUniform_SeededGpuPathHonorsSeedAndBounds()
	{
		Vector first = Vector.RandomUniformX(32, 2f, 4f, seed: 42, gpu: Gpu);
		Vector second = Vector.RandomUniformX(32, 2f, 4f, seed: 42, gpu: Gpu);

		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= 2f && value < 4f);
	}

	[Fact]
	public void RandomUniform_ExtremeFiniteBoundsRemainFiniteAndInRange()
	{
		Vector vector = Vector.RandomUniformX(256, -float.MaxValue, float.MaxValue, seed: 7, gpu: Gpu);

		vector.ToArray().Should().OnlyContain(value =>
			float.IsFinite(value) && value >= -float.MaxValue && value < float.MaxValue);
	}

	[Fact]
	public void Factories_RejectInvalidRandomBounds()
	{
		Action equal = () => Vector.RandomUniformX(1, 2f, 2f, seed: 1, gpu: Gpu);
		Action reversed = () => Vector.RandomUniformX(1, 3f, 2f, seed: 1, gpu: Gpu);

		equal.Should().Throw<ArgumentOutOfRangeException>();
		reversed.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void GpuFactories_LeaveResultDeviceResidentUntilRead()
	{
		Vector vector = Vector.FillX(3f, 64, gpu: Gpu);

		vector.Residence.Should().Be(Residence.Gpu);
		vector.LiveCount.Should().Be(0);
	}
}
