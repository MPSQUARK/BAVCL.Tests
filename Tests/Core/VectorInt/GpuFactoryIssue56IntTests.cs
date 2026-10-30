using BAVCL.Tests.Helpers;

namespace BAVCL.Tests.Core.VectorIntTests;

public class GpuFactoryIssue56IntTests(GpuTestFixture fixture) : GpuTestBase(fixture)
{
	[Fact]
	public void Factories_PreserveShapeAndIntegerSequenceSemantics()
	{
		VectorInt arange = VectorInt.Arange(Gpu, 5, -1, 2, columns: 2);
		VectorInt linspace = VectorInt.Linspace(Gpu, 0, 10, 4);

		arange.ToArray().Should().Equal([5, 3, 1]);
		arange.Columns.Should().Be(2);
		linspace.ToArray().Should().Equal([0, 3, 6, 9]);
	}

	[Fact]
	public void FillFactories_UseGpuAndCpuFallbackWithCorrectValues()
	{
		VectorInt zeros = VectorInt.Zeros(Gpu, 4);
		VectorInt ones = VectorInt.Ones(Gpu, 4);
		VectorInt cpuZeros = VectorInt.Zeros(Gpu, 4, cache: false);

		zeros.Residence.Should().Be(Residence.Gpu);
		ones.Residence.Should().Be(Residence.Gpu);
		zeros.ToArray().Should().Equal([0, 0, 0, 0]);
		ones.ToArray().Should().Equal([1, 1, 1, 1]);
		cpuZeros.Residence.Should().Be(Residence.Cpu);
		cpuZeros.ToArray().Should().Equal([0, 0, 0, 0]);
	}

	[Fact]
	public void Linspace_CpuFallbackMatchesIntegerStepSemantics()
	{
		VectorInt values = VectorInt.Linspace(Gpu, 0, 10, 4, cache: false);

		values.ToArray().Should().Equal([0, 3, 6, 9]);
	}

	[Fact]
	public void UniformRandom_SeededGpuPathIsDeterministicAndHalfOpen()
	{
		VectorInt first = VectorInt.UniformRandom(Gpu, 256, -4, 7, seed: 1234);
		VectorInt second = VectorInt.UniformRandom(Gpu, 256, -4, 7, seed: 1234);

		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= -4 && value < 7);
	}

	[Fact]
	public void UniformRandom_CpuFallbackHonorsSeedAndBounds()
	{
		VectorInt first = VectorInt.UniformRandom(Gpu, 32, 2, 9, seed: 42, cache: false);
		VectorInt second = VectorInt.UniformRandom(Gpu, 32, 2, 9, seed: 42, cache: false);

		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= 2 && value < 9);
	}

	[Fact]
	public void UniformRandom_FullIntRangeRemainsWithinExclusiveBounds()
	{
		VectorInt vector = VectorInt.UniformRandom(
			Gpu, 256, int.MinValue, int.MaxValue, seed: 7);

		vector.ToArray().Should().OnlyContain(value =>
			value >= int.MinValue && value < int.MaxValue);
	}

	[Fact]
	public void UniformRandom_RejectsInvalidBounds()
	{
		Action equal = () => VectorInt.UniformRandom(Gpu, 1, 2, 2, seed: 1);
		Action reversed = () => VectorInt.UniformRandom(Gpu, 1, 3, 2, seed: 1);

		equal.Should().Throw<ArgumentOutOfRangeException>();
		reversed.Should().Throw<ArgumentOutOfRangeException>();
	}
}
