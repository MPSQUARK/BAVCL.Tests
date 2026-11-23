using BAVCL.Tests.Helpers;

namespace BAVCL.Tests.Core.VectorIntTests;

public class GpuFactoryIssue56IntTests(GpuTestFixture fixture) : GpuTestBase(fixture)
{
	[Fact]
	public void FillFactories_UseGpuWithCorrectValues()
	{
		VectorInt zeros = VectorInt.ZerosX(Gpu, 4);
		VectorInt ones = VectorInt.OnesX(Gpu, 4);

		zeros.Residence.Should().Be(Residence.Gpu);
		ones.Residence.Should().Be(Residence.Gpu);
		zeros.ToArray().Should().Equal([0, 0, 0, 0]);
		ones.ToArray().Should().Equal([1, 1, 1, 1]);
	}

	[Fact]
	public void RandomUniform_SeededGpuPathIsDeterministicAndHalfOpen()
	{
		VectorInt first = VectorInt.RandomUniformX(Gpu, 256, -4, 7, seed: 1234);
		VectorInt second = VectorInt.RandomUniformX(Gpu, 256, -4, 7, seed: 1234);

		first.Residence.Should().Be(Residence.Gpu);
		second.Residence.Should().Be(Residence.Gpu);
		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= -4 && value < 7);
	}

	[Fact]
	public void RandomUniform_SeededGpuPathHonorsSeedAndBounds()
	{
		VectorInt first = VectorInt.RandomUniformX(Gpu, 32, 2, 9, seed: 42);
		VectorInt second = VectorInt.RandomUniformX(Gpu, 32, 2, 9, seed: 42);

		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= 2 && value < 9);
	}

	[Fact]
	public void RandomUniform_FullIntRangeRemainsWithinExclusiveBounds()
	{
		VectorInt vector = VectorInt.RandomUniformX(
			Gpu, 256, int.MinValue, int.MaxValue, seed: 7);

		vector.ToArray().Should().OnlyContain(value =>
			value >= int.MinValue && value < int.MaxValue);
	}

	[Fact]
	public void RandomUniform_RejectsInvalidBounds()
	{
		Action equal = () => VectorInt.RandomUniformX(Gpu, 1, 2, 2, seed: 1);
		Action reversed = () => VectorInt.RandomUniformX(Gpu, 1, 3, 2, seed: 1);

		equal.Should().Throw<ArgumentOutOfRangeException>();
		reversed.Should().Throw<ArgumentOutOfRangeException>();
	}
}
