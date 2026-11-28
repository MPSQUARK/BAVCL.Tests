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
		Vector zeros = Vector.ZerosX(length, gpu: Gpu);
		Vector ones = Vector.OnesX(length, gpu: Gpu);
		Vector filled = Vector.FillX(2.5f, length, gpu: Gpu);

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
		Vector.ZerosX(6, columns: 3, gpu: Gpu).Columns.Should().Be(3);
		Vector.OnesX(6, columns: 2, gpu: Gpu).Columns.Should().Be(2);
		Vector.FillX(1f, 6, columns: 6, gpu: Gpu).Columns.Should().Be(6);
	}

	[Fact]
	public void ZerosX_NegativeLength_Throws()
	{
		Action act = () => Vector.ZerosX(-1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(9)]
	public void VectorInt_ZerosX_OnesX_FillX_ReturnConstantsOnGpu(int length)
	{
		VectorInt zeros = VectorInt.ZerosX(length, gpu: Gpu);
		VectorInt ones = VectorInt.OnesX(length, gpu: Gpu);
		VectorInt filled = VectorInt.FillX(-4, length, gpu: Gpu);

		zeros.Residence.Should().Be(Residence.Gpu);
		zeros.ToArray().All(value => value == 0).Should().BeTrue();
		ones.ToArray().All(value => value == 1).Should().BeTrue();
		filled.ToArray().All(value => value == -4).Should().BeTrue();
	}

	[Fact]
	public void Vector3_ZerosX_FillX_ReturnConstantsOnGpu()
	{
		var zeros = BAVCL.Geometric.Vector3.ZerosX(9, gpu: Gpu);
		var filled = BAVCL.Geometric.Vector3.FillX(0.5f, 9, gpu: Gpu);

		zeros.ToArray().Should().Equal(new float[9]);
		filled.ToArray().Should().Equal(Enumerable.Repeat(0.5f, 9).ToArray());
	}

	[Fact]
	public void ZerosIPX_OnesIPX_FillIPX_PreserveLengthAndColumns()
	{
		Vector zeros = new([1f, 2f, 3f, 4f, 5f, 6f], columns: 3, gpu: Gpu);
		Vector ones = new([1f, 2f, 3f, 4f, 5f, 6f], columns: 3, gpu: Gpu);
		Vector filled = new([1f, 2f, 3f, 4f, 5f, 6f], columns: 3, gpu: Gpu);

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
		VectorInt zeros = new([1, 2, 3, 4], columns: 2, gpu: Gpu);
		VectorInt ones = new([1, 2, 3, 4], columns: 2, gpu: Gpu);
		VectorInt filled = new([1, 2, 3, 4], columns: 2, gpu: Gpu);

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
		Vector vector = new(Array.Empty<float>(), columns: 2, upload: Upload.Defer, gpu: Gpu);

		Action act = () => vector.FillIPX(3f);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void GpuFactories_RejectZeroLengthAndEmptyRanges()
	{
		Action[] factories =
		[
			() => Vector.ZerosX(0, gpu: Gpu),
			() => Vector.OnesX(0, gpu: Gpu),
			() => Vector.FillX(1f, 0, gpu: Gpu),
			() => Vector.RandomX(0, gpu: Gpu),
			() => Vector.RandomUniformX(0, 0f, 1f, gpu: Gpu),
			() => Vector.RandomNormalX(0, gpu: Gpu),
			() => Vector.LinspaceX(0f, 1f, 0, gpu: Gpu),
			() => Vector.ArangeX(0f, 0f, 1f, gpu: Gpu),
			() => Vector.ArangeX(0f, 4f, -1f, gpu: Gpu),
			() => BAVCL.Geometric.Vector3.ZerosX(0, gpu: Gpu),
			() => VectorInt.ZerosX(0, gpu: Gpu),
			() => VectorInt.OnesX(0, gpu: Gpu),
			() => VectorInt.FillX(1, 0, gpu: Gpu),
			() => VectorInt.RandomUniformX(0, 0, 5, gpu: Gpu),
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

		Vector actual = Vector.ArangeX(start, end, interval, gpu: Gpu);

		actual.Residence.Should().Be(Residence.Gpu);
		actual.ToArray().ShouldBeCloseTo(expected);
	}

	[Fact]
	public void ArangeX_SingleSample_IsCachedInSync()
	{
		Vector actual = Vector.ArangeX(0f, 1f, 1f, gpu: Gpu);

		actual.Residence.Should().Be(Residence.InSync);
		actual.ToArray().Should().Equal([0f]);
	}

	[Fact]
	public void ArangeX_ReshapesToColumns()
	{
		Vector vector = Vector.ArangeX(0f, 6f, 1f, columns: 3, gpu: Gpu);

		vector.Columns.Should().Be(3);
		vector.ToArray().ShouldBeCloseTo([0f, 1f, 2f, 3f, 4f, 5f]);
	}

	[Fact]
	public void ArangeX_ExactQuotient_ExcludesEnd()
	{
		// 0.3f / 0.1f is exactly 3 in float, so the end is not a sample.
		Vector.ArangeX(0f, 0.3f, 0.1f, gpu: Gpu).ToArray().Should().Equal([0f, 0.1f, 0.2f]);
	}

	[Fact]
	public void ArangeX_ZeroInterval_Throws()
	{
		Action act = () => Vector.ArangeX(0f, 1f, 0f, gpu: Gpu);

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

		Vector actual = Vector.LinspaceX(start, end, steps, gpu: Gpu);

		actual.Residence.Should().Be(Residence.Gpu);
		actual.ToArray().ShouldBeCloseTo(expected);
	}

	[Fact]
	public void LinspaceX_SingleStep_IsCachedInSync()
	{
		Vector actual = Vector.LinspaceX(7f, 99f, 1, gpu: Gpu);

		actual.Residence.Should().Be(Residence.InSync);
		actual.ToArray().Should().Equal([7f]);
	}

	[Fact]
	public void LinspaceX_IncludesBothEndpointsAndReshapes()
	{
		Vector vector = Vector.LinspaceX(0.1f, 0.7f, 7, columns: 7, gpu: Gpu);

		float[] values = vector.ToArray();
		values[0].ShouldBeCloseTo(0.1f);
		values[^1].ShouldBeCloseTo(0.7f);
		vector.Columns.Should().Be(7);
	}

	[Fact]
	public void LinspaceX_LargeCount_MatchesCpuReference()
	{
		float[] expected = GeneratorsModule.Linspace(-3f, 5f, 50_000);

		Vector.LinspaceX(-3f, 5f, 50_000, gpu: Gpu).ToArray().ShouldBeCloseTo(expected);
	}

	[Fact]
	public void LinspaceX_NegativeCount_Throws()
	{
		Action act = () => Vector.LinspaceX(0f, 1f, -1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void RandomX_SeededIsDeterministicAndHalfOpen()
	{
		Vector first = Vector.RandomX(256, seed: 1234, gpu: Gpu);
		Vector second = Vector.RandomX(256, seed: 1234, gpu: Gpu);

		first.Residence.Should().Be(Residence.Gpu);
		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= 0f && value < 1f);
	}

	[Fact]
	public void RandomX_MatchesUnitRangeUniformX()
	{
		float[] unit = Vector.RandomX(1_000, seed: 21, gpu: Gpu).ToArray();
		float[] range = Vector.RandomUniformX(1_000, 0f, 1f, seed: 21, gpu: Gpu).ToArray();

		unit.Should().Equal(range);
	}

	[Fact]
	public void RandomX_MeanMatchesMidpoint()
	{
		float[] values = Vector.RandomX(200_000, seed: 99, gpu: Gpu).ToArray();

		values.Average().Should().BeInRange(0.49f, 0.51f);
	}

	[Fact]
	public void RandomX_IsFlatAcrossBins()
	{
		float[] values = Vector.RandomX(200_000, seed: 17, gpu: Gpu).ToArray();
		int[] bins = new int[10];
		foreach (float value in values)
			bins[Math.Min((int)(value * 10f), 9)]++;

		bins.Should().AllSatisfy(count => count.Should().BeInRange(19_000, 21_000));
	}

	[Fact]
	public void RandomX_KeepsColumnsAndHandlesSingle()
	{
		Vector.RandomX(12, seed: 3, columns: 4, gpu: Gpu).Columns.Should().Be(4);
		Vector single = Vector.RandomX(1, seed: 3, gpu: Gpu);

		single.Length.Should().Be(1);
		single.ToArray().Should().OnlyContain(value => value >= 0f && value < 1f);
	}

	[Fact]
	public void RandomUniformX_SeededIsDeterministicAndHalfOpen()
	{
		Vector first = Vector.RandomUniformX(256, -2f, 3f, seed: 1234, gpu: Gpu);
		Vector second = Vector.RandomUniformX(256, -2f, 3f, seed: 1234, gpu: Gpu);

		first.Residence.Should().Be(Residence.Gpu);
		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= -2f && value < 3f);
	}

	[Fact]
	public void RandomUniformX_MeanMatchesMidpoint()
	{
		float[] values = Vector.RandomUniformX(200_000, 0f, 1f, seed: 99, gpu: Gpu).ToArray();

		values.Average().Should().BeInRange(0.49f, 0.51f);
	}

	[Fact]
	public void RandomUniformX_IsFlatAcrossBins()
	{
		float[] values = Vector.RandomUniformX(200_000, 0f, 1f, seed: 17, gpu: Gpu).ToArray();
		int[] bins = new int[10];
		foreach (float value in values)
			bins[Math.Min((int)(value * 10f), 9)]++;

		bins.Should().AllSatisfy(count => count.Should().BeInRange(19_000, 21_000));
	}

	[Fact]
	public void VectorIntRandomUniformX_IsFlatAcrossBins()
	{
		int[] values = VectorInt.RandomUniformX(200_000, 0, 10, seed: 17, gpu: Gpu).ToArray();
		int[] counts = new int[10];
		foreach (int value in values)
			counts[value]++;

		counts.Should().AllSatisfy(count => count.Should().BeInRange(19_000, 21_000));
	}

	[Fact]
	public void RandomUniformX_SingleSample_IsWithinBounds()
	{
		Vector vector = Vector.RandomUniformX(1, 4f, 5f, seed: 2, gpu: Gpu);

		vector.Length.Should().Be(1);
		vector.ToArray().Should().OnlyContain(value => value >= 4f && value < 5f);
	}

	[Fact]
	public void RandomUniformX_Unseeded_HasRequestedShape()
	{
		Vector vector = Vector.RandomUniformX(12, 0f, 1f, columns: 4, gpu: Gpu);

		vector.Length.Should().Be(12);
		vector.Columns.Should().Be(4);
		vector.ToArray().Should().OnlyContain(value => value >= 0f && value < 1f);
	}

	[Fact]
	public void RandomUniformX_ZeroLength_Throws()
	{
		Action act = () => Vector.RandomUniformX(0, 0f, 1f, seed: 1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void VectorIntRandomUniformX_SeededIsDeterministicAndHalfOpen()
	{
		VectorInt first = VectorInt.RandomUniformX(256, -4, 7, seed: 1234, gpu: Gpu);
		VectorInt second = VectorInt.RandomUniformX(256, -4, 7, seed: 1234, gpu: Gpu);

		first.Residence.Should().Be(Residence.Gpu);
		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= -4 && value < 7);
	}

	[Fact]
	public void VectorIntRandomUniformX_CoversEveryValueInExclusiveRange()
	{
		int[] values = VectorInt.RandomUniformX(2_000, 0, 5, seed: 8, gpu: Gpu).ToArray();

		values.Distinct().Should().BeEquivalentTo([0, 1, 2, 3, 4]);
	}

	[Fact]
	public void VectorIntRandomUniformX_MeanMatchesMidpoint()
	{
		int[] values = VectorInt.RandomUniformX(200_000, 0, 10, seed: 5, gpu: Gpu).ToArray();

		double mean = values.Average();

		mean.Should().BeInRange(4.4, 4.6);
	}

	[Fact]
	public void VectorIntRandomUniformX_Unseeded_HasRequestedShape()
	{
		VectorInt vector = VectorInt.RandomUniformX(10, 2, 9, columns: 5, gpu: Gpu);

		vector.Length.Should().Be(10);
		vector.Columns.Should().Be(5);
		vector.ToArray().Should().OnlyContain(value => value >= 2 && value < 9);
	}

	[Theory]
	[InlineData(2f, 2f)]
	[InlineData(3f, 2f)]
	public void RandomUniformX_RejectsNonIncreasingBounds(float minimum, float maximum)
	{
		Action act = () => Vector.RandomUniformX(4, minimum, maximum, seed: 1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(2, 2)]
	[InlineData(3, 2)]
	public void VectorIntRandomUniformX_RejectsNonIncreasingBounds(int minimum, int maximum)
	{
		Action act = () => VectorInt.RandomUniformX(4, minimum, maximum, seed: 1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void RandomNormalX_SeededIsDeterministic()
	{
		Vector first = Vector.RandomNormalX(256, 1f, 2f, seed: 1234, gpu: Gpu);
		Vector second = Vector.RandomNormalX(256, 1f, 2f, seed: 1234, gpu: Gpu);

		first.Residence.Should().Be(Residence.Gpu);
		first.ToArray().Should().Equal(second.ToArray());
	}

	[Fact]
	public void RandomNormalX_MomentsMatchParameters()
	{
		float[] values = Vector.RandomNormalX(200_000, 3f, 2f, seed: 7, gpu: Gpu).ToArray();
		double mean = values.Average();
		double stdDev = Math.Sqrt(values.Sum(value => (value - mean) * (value - mean)) / values.Length);

		mean.Should().BeInRange(2.98, 3.02);
		stdDev.Should().BeInRange(1.98, 2.02);
	}

	[Fact]
	public void RandomNormalX_TailMassMatchesStandardNormal()
	{
		float[] values = Vector.RandomNormalX(200_000, seed: 11, gpu: Gpu).ToArray();
		double count = values.Length;

		(values.Count(value => Math.Abs(value) <= 1f) / count).Should().BeInRange(0.675, 0.692);
		(values.Count(value => Math.Abs(value) <= 2f) / count).Should().BeInRange(0.94, 0.96);
		(values.Count(value => value < -1.96f) / count).Should().BeInRange(0.0225, 0.0275);
	}

	[Fact]
	public void RandomNormalX_ZeroStdDevIsConstantMean()
	{
		Vector.RandomNormalX(5, 4f, 0f, seed: 1, gpu: Gpu).ToArray().Should().Equal(Enumerable.Repeat(4f, 5).ToArray());
	}

	[Fact]
	public void RandomNormalX_NegativeStdDev_Throws()
	{
		Action act = () => Vector.RandomNormalX(4, 0f, -1f, seed: 1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void RandomNormalX_NaNStdDev_Throws()
	{
		Action act = () => Vector.RandomNormalX(4, 0f, float.NaN, seed: 1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f)]
	[InlineData(0f, float.NaN)]
	[InlineData(float.NegativeInfinity, 1f)]
	[InlineData(0f, float.PositiveInfinity)]
	public void RandomUniformX_NonFiniteOrNaNBound_Throws(float low, float high)
	{
		Action act = () => Vector.RandomUniformX(4, low, high, seed: 1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f)]
	[InlineData(0f, float.PositiveInfinity)]
	public void RandomNormalX_NonFiniteMeanOrStdDev_Throws(float mean, float stdDev)
	{
		Action act = () => Vector.RandomNormalX(4, mean, stdDev, seed: 1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f, 3)]
	[InlineData(0f, float.NaN, 3)]
	[InlineData(float.NegativeInfinity, 1f, 3)]
	[InlineData(0f, float.PositiveInfinity, 3)]
	public void LinspaceX_NonFiniteBound_Throws(float start, float end, int steps)
	{
		Action act = () => Vector.LinspaceX(start, end, steps, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f, 1f)]
	[InlineData(0f, float.PositiveInfinity, 1f)]
	[InlineData(0f, 1f, float.NaN)]
	[InlineData(0f, 1f, float.PositiveInfinity)]
	public void ArangeX_NonFiniteArgument_Throws(float start, float end, float interval)
	{
		Action act = () => Vector.ArangeX(start, end, interval, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void RandomUniformX_NeverReachesHighWhenRoundingWouldReachIt()
	{
		float high = MathF.BitIncrement(1f);

		float[] values = Vector.RandomUniformX(10_000, 1f, high, seed: 3, gpu: Gpu).ToArray();

		values.Should().OnlyContain(value => value >= 1f && value < high);
	}

	[Fact]
	public void RandomNormalX_KeepsColumnsAndHandlesSingle()
	{
		Vector.RandomNormalX(12, columns: 4, gpu: Gpu).Columns.Should().Be(4);
		Vector.RandomNormalX(1, seed: 1, gpu: Gpu).Length.Should().Be(1);
	}
}
