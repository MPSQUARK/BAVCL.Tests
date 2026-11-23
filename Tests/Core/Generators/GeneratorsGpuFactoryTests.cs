using BAVCL.Modules.Generators;
using BAVCL.Tests.Helpers;

namespace BAVCL.Tests.Core.GeneratorsTests;

public class GeneratorsGpuFactoryTests(GpuTestFixture fixture) : GpuTestBase(fixture)
{
	[Theory]
	[InlineData(1)]
	[InlineData(100_000)]
	public void ZerosX_OnesX_FillX_ReturnConstantsOnGpu(int length)
	{
		Vector zeros = Vector.ZerosX(Gpu, length);
		Vector ones = Vector.OnesX(Gpu, length);
		Vector filled = Vector.FillX(Gpu, 2.5f, length);

		zeros.Residence.Should().Be(Residence.Gpu);
		ones.Residence.Should().Be(Residence.Gpu);
		filled.Residence.Should().Be(Residence.Gpu);
		zeros.ToArray().All(value => value == 0f).Should().BeTrue();
		ones.ToArray().All(value => value == 1f).Should().BeTrue();
		filled.ToArray().All(value => value == 2.5f).Should().BeTrue();
		zeros.Length.Should().Be(length);
	}

	[Fact]
	public void ZerosX_OnesX_FillX_KeepColumns()
	{
		Vector.ZerosX(Gpu, 6, columns: 3).Columns.Should().Be(3);
		Vector.OnesX(Gpu, 6, columns: 2).Columns.Should().Be(2);
		Vector.FillX(Gpu, 1f, 6, columns: 6).Columns.Should().Be(6);
	}

	[Fact]
	public void ZerosX_NegativeLength_Throws()
	{
		Action act = () => Vector.ZerosX(Gpu, -1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(9)]
	public void VectorInt_ZerosX_OnesX_FillX_ReturnConstantsOnGpu(int length)
	{
		VectorInt zeros = VectorInt.ZerosX(Gpu, length);
		VectorInt ones = VectorInt.OnesX(Gpu, length);
		VectorInt filled = VectorInt.FillX(Gpu, -4, length);

		zeros.Residence.Should().Be(Residence.Gpu);
		zeros.ToArray().All(value => value == 0).Should().BeTrue();
		ones.ToArray().All(value => value == 1).Should().BeTrue();
		filled.ToArray().All(value => value == -4).Should().BeTrue();
	}

	[Fact]
	public void Vector3_ZerosX_FillX_ReturnConstantsOnGpu()
	{
		var zeros = BAVCL.Geometric.Vector3.ZerosX(Gpu, 9);
		var filled = BAVCL.Geometric.Vector3.FillX(Gpu, 0.5f, 9);

		zeros.ToArray().Should().Equal(new float[9]);
		filled.ToArray().Should().Equal(Enumerable.Repeat(0.5f, 9).ToArray());
	}

	[Fact]
	public void ZerosIPX_OnesIPX_FillIPX_PreserveLengthAndColumns()
	{
		Vector zeros = new(Gpu, [1f, 2f, 3f, 4f, 5f, 6f], columns: 3);
		Vector ones = new(Gpu, [1f, 2f, 3f, 4f, 5f, 6f], columns: 3);
		Vector filled = new(Gpu, [1f, 2f, 3f, 4f, 5f, 6f], columns: 3);

		zeros.ZerosIPX();
		ones.OnesIPX();
		filled.FillIPX(-2.5f);

		zeros.ToArray().Should().Equal(new float[6]);
		ones.ToArray().Should().Equal(Enumerable.Repeat(1f, 6).ToArray());
		filled.ToArray().Should().Equal(Enumerable.Repeat(-2.5f, 6).ToArray());
		filled.Columns.Should().Be(3);
		filled.Length.Should().Be(6);
	}

	[Fact]
	public void VectorInt_ZerosIPX_OnesIPX_FillIPX_PreserveLengthAndColumns()
	{
		VectorInt zeros = new(Gpu, [1, 2, 3, 4], columns: 2);
		VectorInt ones = new(Gpu, [1, 2, 3, 4], columns: 2);
		VectorInt filled = new(Gpu, [1, 2, 3, 4], columns: 2);

		zeros.ZerosIPX();
		ones.OnesIPX();
		filled.FillIPX(8);

		zeros.ToArray().Should().Equal([0, 0, 0, 0]);
		ones.ToArray().Should().Equal([1, 1, 1, 1]);
		filled.ToArray().Should().Equal([8, 8, 8, 8]);
		filled.Columns.Should().Be(2);
	}

	[Fact]
	public void InPlaceX_EmptyVector_Throws()
	{
		Vector vector = new(Gpu, Array.Empty<float>(), columns: 2, cache: false);

		Action act = () => vector.FillIPX(3f);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void GpuFactories_RejectZeroLengthAndEmptyRanges()
	{
		Action[] factories =
		[
			() => Vector.ZerosX(Gpu, 0),
			() => Vector.OnesX(Gpu, 0),
			() => Vector.FillX(Gpu, 1f, 0),
			() => Vector.RandomX(Gpu, 0),
			() => Vector.RandomUniformX(Gpu, 0, 0f, 1f),
			() => Vector.RandomNormalX(Gpu, 0),
			() => Vector.LinspaceX(Gpu, 0f, 1f, 0),
			() => Vector.ArangeX(Gpu, 0f, 0f, 1f),
			() => Vector.ArangeX(Gpu, 0f, 4f, -1f),
			() => BAVCL.Geometric.Vector3.ZerosX(Gpu, 0),
			() => VectorInt.ZerosX(Gpu, 0),
			() => VectorInt.OnesX(Gpu, 0),
			() => VectorInt.FillX(Gpu, 1, 0),
			() => VectorInt.RandomUniformX(Gpu, 0, 0, 5),
		];

		foreach (Action factory in factories)
			factory.Should().Throw<ArgumentException>();
	}

	[Theory]
	[InlineData(0f, 4f, 1f)]
	[InlineData(0f, 10f, 3f)]
	[InlineData(8f, 2f, 2f)]
	[InlineData(5f, 0f, -2f)]
	[InlineData(0f, -4f, -1f)]
	[InlineData(1f, 8f, 2f)]
	[InlineData(2f, 8f, 2f)]
	[InlineData(0f, 1f, 0.3f)]
	public void ArangeX_MatchesCpuReferenceOnGpu(float start, float end, float interval)
	{
		float[] expected = GeneratorsModule.Arange(start, end, interval);

		Vector actual = Vector.ArangeX(Gpu, start, end, interval);

		actual.Residence.Should().Be(Residence.Gpu);
		actual.ToArray().ShouldBeCloseTo(expected);
	}

	[Fact]
	public void ArangeX_SingleSample_IsCachedInSync()
	{
		Vector actual = Vector.ArangeX(Gpu, 0f, 1f, 1f);

		actual.Residence.Should().Be(Residence.InSync);
		actual.ToArray().Should().Equal([0f]);
	}

	[Fact]
	public void ArangeX_ReshapesToColumns()
	{
		Vector vector = Vector.ArangeX(Gpu, 0f, 6f, 1f, columns: 3);

		vector.Columns.Should().Be(3);
		vector.ToArray().ShouldBeCloseTo([0f, 1f, 2f, 3f, 4f, 5f]);
	}

	[Fact]
	public void ArangeX_ExactQuotient_ExcludesEnd()
	{
		// 0.3f / 0.1f is exactly 3 in float, so the end is not a sample.
		Vector.ArangeX(Gpu, 0f, 0.3f, 0.1f).ToArray().Should().Equal([0f, 0.1f, 0.2f]);
	}

	[Fact]
	public void ArangeX_ZeroInterval_Throws()
	{
		Action act = () => Vector.ArangeX(Gpu, 0f, 1f, 0f);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(0f, 1f, 2)]
	[InlineData(-1f, 1f, 5)]
	[InlineData(0f, 10f, 4)]
	[InlineData(0f, 4f, 3)]
	public void LinspaceX_MatchesCpuReferenceOnGpu(float start, float end, int steps)
	{
		float[] expected = GeneratorsModule.Linspace(start, end, steps);

		Vector actual = Vector.LinspaceX(Gpu, start, end, steps);

		actual.Residence.Should().Be(Residence.Gpu);
		actual.ToArray().ShouldBeCloseTo(expected);
	}

	[Fact]
	public void LinspaceX_SingleStep_IsCachedInSync()
	{
		Vector actual = Vector.LinspaceX(Gpu, 7f, 99f, 1);

		actual.Residence.Should().Be(Residence.InSync);
		actual.ToArray().Should().Equal([7f]);
	}

	[Fact]
	public void LinspaceX_IncludesBothEndpointsAndReshapes()
	{
		Vector vector = Vector.LinspaceX(Gpu, 0.1f, 0.7f, 7, columns: 7);

		float[] values = vector.ToArray();
		values[0].ShouldBeCloseTo(0.1f);
		values[^1].ShouldBeCloseTo(0.7f);
		vector.Columns.Should().Be(7);
	}

	[Fact]
	public void LinspaceX_LargeCount_MatchesCpuReference()
	{
		float[] expected = GeneratorsModule.Linspace(-3f, 5f, 50_000);

		Vector.LinspaceX(Gpu, -3f, 5f, 50_000).ToArray().ShouldBeCloseTo(expected);
	}

	[Fact]
	public void LinspaceX_NegativeCount_Throws()
	{
		Action act = () => Vector.LinspaceX(Gpu, 0f, 1f, -1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void RandomX_SeededIsDeterministicAndHalfOpen()
	{
		Vector first = Vector.RandomX(Gpu, 256, seed: 1234);
		Vector second = Vector.RandomX(Gpu, 256, seed: 1234);

		first.Residence.Should().Be(Residence.Gpu);
		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= 0f && value < 1f);
	}

	[Fact]
	public void RandomX_MatchesUnitRangeUniformX()
	{
		float[] unit = Vector.RandomX(Gpu, 1_000, seed: 21).ToArray();
		float[] range = Vector.RandomUniformX(Gpu, 1_000, 0f, 1f, seed: 21).ToArray();

		unit.Should().Equal(range);
	}

	[Fact]
	public void RandomX_MeanMatchesMidpoint()
	{
		float[] values = Vector.RandomX(Gpu, 200_000, seed: 99).ToArray();

		values.Average().Should().BeInRange(0.49f, 0.51f);
	}

	[Fact]
	public void RandomX_IsFlatAcrossBins()
	{
		float[] values = Vector.RandomX(Gpu, 200_000, seed: 17).ToArray();
		int[] bins = new int[10];
		foreach (float value in values)
			bins[Math.Min((int)(value * 10f), 9)]++;

		bins.Should().AllSatisfy(count => count.Should().BeInRange(19_000, 21_000));
	}

	[Fact]
	public void RandomX_KeepsColumnsAndHandlesSingle()
	{
		Vector.RandomX(Gpu, 12, seed: 3, columns: 4).Columns.Should().Be(4);
		Vector single = Vector.RandomX(Gpu, 1, seed: 3);

		single.Length.Should().Be(1);
		single.ToArray().Should().OnlyContain(value => value >= 0f && value < 1f);
	}

	[Fact]
	public void RandomUniformX_SeededIsDeterministicAndHalfOpen()
	{
		Vector first = Vector.RandomUniformX(Gpu, 256, -2f, 3f, seed: 1234);
		Vector second = Vector.RandomUniformX(Gpu, 256, -2f, 3f, seed: 1234);

		first.Residence.Should().Be(Residence.Gpu);
		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= -2f && value < 3f);
	}

	[Fact]
	public void RandomUniformX_MeanMatchesMidpoint()
	{
		float[] values = Vector.RandomUniformX(Gpu, 200_000, 0f, 1f, seed: 99).ToArray();

		values.Average().Should().BeInRange(0.49f, 0.51f);
	}

	[Fact]
	public void RandomUniformX_IsFlatAcrossBins()
	{
		float[] values = Vector.RandomUniformX(Gpu, 200_000, 0f, 1f, seed: 17).ToArray();
		int[] bins = new int[10];
		foreach (float value in values)
			bins[Math.Min((int)(value * 10f), 9)]++;

		bins.Should().AllSatisfy(count => count.Should().BeInRange(19_000, 21_000));
	}

	[Fact]
	public void VectorIntRandomUniformX_IsFlatAcrossBins()
	{
		int[] values = VectorInt.RandomUniformX(Gpu, 200_000, 0, 10, seed: 17).ToArray();
		int[] counts = new int[10];
		foreach (int value in values)
			counts[value]++;

		counts.Should().AllSatisfy(count => count.Should().BeInRange(19_000, 21_000));
	}

	[Fact]
	public void RandomUniformX_SingleSample_IsWithinBounds()
	{
		Vector vector = Vector.RandomUniformX(Gpu, 1, 4f, 5f, seed: 2);

		vector.Length.Should().Be(1);
		vector.ToArray().Should().OnlyContain(value => value >= 4f && value < 5f);
	}

	[Fact]
	public void RandomUniformX_Unseeded_HasRequestedShape()
	{
		Vector vector = Vector.RandomUniformX(Gpu, 12, 0f, 1f, columns: 4);

		vector.Length.Should().Be(12);
		vector.Columns.Should().Be(4);
		vector.ToArray().Should().OnlyContain(value => value >= 0f && value < 1f);
	}

	[Fact]
	public void RandomUniformX_ZeroLength_Throws()
	{
		Action act = () => Vector.RandomUniformX(Gpu, 0, 0f, 1f, seed: 1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void VectorIntRandomUniformX_SeededIsDeterministicAndHalfOpen()
	{
		VectorInt first = VectorInt.RandomUniformX(Gpu, 256, -4, 7, seed: 1234);
		VectorInt second = VectorInt.RandomUniformX(Gpu, 256, -4, 7, seed: 1234);

		first.Residence.Should().Be(Residence.Gpu);
		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= -4 && value < 7);
	}

	[Fact]
	public void VectorIntRandomUniformX_CoversEveryValueInExclusiveRange()
	{
		int[] values = VectorInt.RandomUniformX(Gpu, 2_000, 0, 5, seed: 8).ToArray();

		values.Distinct().Should().BeEquivalentTo([0, 1, 2, 3, 4]);
	}

	[Fact]
	public void VectorIntRandomUniformX_MeanMatchesMidpoint()
	{
		int[] values = VectorInt.RandomUniformX(Gpu, 200_000, 0, 10, seed: 5).ToArray();

		double mean = values.Average();

		mean.Should().BeInRange(4.4, 4.6);
	}

	[Fact]
	public void VectorIntRandomUniformX_Unseeded_HasRequestedShape()
	{
		VectorInt vector = VectorInt.RandomUniformX(Gpu, 10, 2, 9, columns: 5);

		vector.Length.Should().Be(10);
		vector.Columns.Should().Be(5);
		vector.ToArray().Should().OnlyContain(value => value >= 2 && value < 9);
	}

	[Theory]
	[InlineData(2f, 2f)]
	[InlineData(3f, 2f)]
	public void RandomUniformX_RejectsNonIncreasingBounds(float minimum, float maximum)
	{
		Action act = () => Vector.RandomUniformX(Gpu, 4, minimum, maximum, seed: 1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(2, 2)]
	[InlineData(3, 2)]
	public void VectorIntRandomUniformX_RejectsNonIncreasingBounds(int minimum, int maximum)
	{
		Action act = () => VectorInt.RandomUniformX(Gpu, 4, minimum, maximum, seed: 1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void RandomNormalX_SeededIsDeterministic()
	{
		Vector first = Vector.RandomNormalX(Gpu, 256, 1f, 2f, seed: 1234);
		Vector second = Vector.RandomNormalX(Gpu, 256, 1f, 2f, seed: 1234);

		first.Residence.Should().Be(Residence.Gpu);
		first.ToArray().Should().Equal(second.ToArray());
	}

	[Fact]
	public void RandomNormalX_MomentsMatchParameters()
	{
		float[] values = Vector.RandomNormalX(Gpu, 200_000, 3f, 2f, seed: 7).ToArray();
		double mean = values.Average();
		double stdDev = Math.Sqrt(values.Sum(value => (value - mean) * (value - mean)) / values.Length);

		mean.Should().BeInRange(2.98, 3.02);
		stdDev.Should().BeInRange(1.98, 2.02);
	}

	[Fact]
	public void RandomNormalX_TailMassMatchesStandardNormal()
	{
		float[] values = Vector.RandomNormalX(Gpu, 200_000, seed: 11).ToArray();
		double count = values.Length;

		(values.Count(value => Math.Abs(value) <= 1f) / count).Should().BeInRange(0.675, 0.692);
		(values.Count(value => Math.Abs(value) <= 2f) / count).Should().BeInRange(0.94, 0.96);
		(values.Count(value => value < -1.96f) / count).Should().BeInRange(0.0225, 0.0275);
	}

	[Fact]
	public void RandomNormalX_ZeroStdDevIsConstantMean()
	{
		Vector.RandomNormalX(Gpu, 5, 4f, 0f, seed: 1).ToArray().Should().Equal(Enumerable.Repeat(4f, 5).ToArray());
	}

	[Fact]
	public void RandomNormalX_NegativeStdDev_Throws()
	{
		Action act = () => Vector.RandomNormalX(Gpu, 4, 0f, -1f, seed: 1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void RandomNormalX_NaNStdDev_Throws()
	{
		Action act = () => Vector.RandomNormalX(Gpu, 4, 0f, float.NaN, seed: 1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f)]
	[InlineData(0f, float.NaN)]
	[InlineData(float.NegativeInfinity, 1f)]
	[InlineData(0f, float.PositiveInfinity)]
	public void RandomUniformX_NonFiniteOrNaNBound_Throws(float low, float high)
	{
		Action act = () => Vector.RandomUniformX(Gpu, 4, low, high, seed: 1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f)]
	[InlineData(0f, float.PositiveInfinity)]
	public void RandomNormalX_NonFiniteMeanOrStdDev_Throws(float mean, float stdDev)
	{
		Action act = () => Vector.RandomNormalX(Gpu, 4, mean, stdDev, seed: 1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f, 3)]
	[InlineData(0f, float.NaN, 3)]
	[InlineData(float.NegativeInfinity, 1f, 3)]
	[InlineData(0f, float.PositiveInfinity, 3)]
	public void LinspaceX_NonFiniteBound_Throws(float start, float end, int steps)
	{
		Action act = () => Vector.LinspaceX(Gpu, start, end, steps);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f, 1f)]
	[InlineData(0f, float.PositiveInfinity, 1f)]
	[InlineData(0f, 1f, float.NaN)]
	[InlineData(0f, 1f, float.PositiveInfinity)]
	public void ArangeX_NonFiniteArgument_Throws(float start, float end, float interval)
	{
		Action act = () => Vector.ArangeX(Gpu, start, end, interval);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void RandomUniformX_NeverReachesHighWhenRoundingWouldReachIt()
	{
		float high = MathF.BitIncrement(1f);

		float[] values = Vector.RandomUniformX(Gpu, 10_000, 1f, high, seed: 3).ToArray();

		values.Should().OnlyContain(value => value >= 1f && value < high);
	}

	[Fact]
	public void RandomNormalX_KeepsColumnsAndHandlesSingle()
	{
		Vector.RandomNormalX(Gpu, 12, columns: 4).Columns.Should().Be(4);
		Vector.RandomNormalX(Gpu, 1, seed: 1).Length.Should().Be(1);
	}
}
