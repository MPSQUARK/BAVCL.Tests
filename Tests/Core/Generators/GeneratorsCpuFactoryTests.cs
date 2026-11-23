using BAVCL.Modules.Generators;
using BAVCL.Tests.Helpers;

namespace BAVCL.Tests.Core.GeneratorsTests;

public class GeneratorsCpuFactoryTests(GpuTestFixture fixture) : GpuTestBase(fixture)
{
	[Theory]
	[InlineData(1)]
	[InlineData(7)]
	public void Zeros_ReturnsZeroFilledVectorOfRequestedLength(int length)
	{
		Vector vector = Vector.Zeros(Gpu, length);

		vector.Length.Should().Be(length);
		vector.ToArray().Should().Equal(new float[length]);
	}

	[Fact]
	public void Zeros_KeepsColumns()
	{
		Vector vector = Vector.Zeros(Gpu, 6, columns: 3);

		vector.Columns.Should().Be(3);
		vector.Length.Should().Be(6);
	}

	[Fact]
	public void Zeros_NegativeLength_Throws()
	{
		Action act = () => Vector.Zeros(Gpu, -1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(5)]
	public void Ones_ReturnsOneFilledVectorOfRequestedLength(int length)
	{
		Vector vector = Vector.Ones(Gpu, length);

		vector.ToArray().Should().Equal(Enumerable.Repeat(1f, length).ToArray());
	}

	[Fact]
	public void Fill_ReturnsConstantAndKeepsColumns()
	{
		Vector vector = Vector.Fill(Gpu, 3.5f, 6, columns: 2);

		vector.Columns.Should().Be(2);
		vector.ToArray().Should().Equal(Enumerable.Repeat(3.5f, 6).ToArray());
	}

	[Fact]
	public void Fill_CacheFalse_StaysOnCpu()
	{
		Vector vector = Vector.Fill(Gpu, 2f, 4, cache: false);

		vector.Residence.Should().Be(Residence.Cpu);
		vector.ToArray().Should().Equal([2f, 2f, 2f, 2f]);
	}

	[Fact]
	public void Fill_DefaultCache_IsSyncedToGpu()
	{
		Vector vector = Vector.Fill(Gpu, 2f, 4);

		vector.Residence.Should().Be(Residence.InSync);
	}

	[Fact]
	public void Vector3Zeros_And_Fill_UseFloatLength()
	{
		var zeros = BAVCL.Geometric.Vector3.Zeros(Gpu, 6);
		var filled = BAVCL.Geometric.Vector3.Fill(Gpu, 1.5f, 6);

		zeros.Length.Should().Be(6);
		zeros.ToArray().Should().Equal(new float[6]);
		filled.ToArray().Should().Equal(Enumerable.Repeat(1.5f, 6).ToArray());
	}

	[Theory]
	[InlineData(4)]
	public void VectorIntZeros_And_Ones_ReturnRequestedLength(int length)
	{
		VectorInt zeros = VectorInt.Zeros(Gpu, length);
		VectorInt ones = VectorInt.Ones(Gpu, length);

		zeros.ToArray().Should().Equal(new int[length]);
		ones.ToArray().Should().Equal(Enumerable.Repeat(1, length).ToArray());
	}

	[Fact]
	public void VectorIntFill_KeepsColumnsAndValue()
	{
		VectorInt vector = VectorInt.Fill(Gpu, 9, 6, columns: 3);

		vector.Columns.Should().Be(3);
		vector.ToArray().Should().Equal(Enumerable.Repeat(9, 6).ToArray());
	}

	[Fact]
	public void VectorIntFill_CacheFalse_StaysOnCpu()
	{
		VectorInt vector = VectorInt.Fill(Gpu, 9, 3, cache: false);

		vector.Residence.Should().Be(Residence.Cpu);
	}

	[Fact]
	public void Arange_CacheFalse_StaysOnCpuWithHalfOpenValues()
	{
		Vector vector = Vector.Arange(Gpu, 0f, 6f, 2f, cache: false);

		vector.Residence.Should().Be(Residence.Cpu);
		vector.ToArray().Should().Equal([0f, 2f, 4f]);
	}

	[Fact]
	public void Linspace_KeepsColumns()
	{
		Vector vector = Vector.Linspace(Gpu, 0f, 1f, 4, columns: 2);

		vector.Columns.Should().Be(2);
		vector.ToArray().ShouldBeCloseTo([0f, 1f / 3f, 2f / 3f, 1f]);
	}

	[Fact]
	public void VectorIntArange_IsHalfOpenAndCpuComputed()
	{
		VectorInt vector = VectorInt.Arange(Gpu, 0, 10, 3);

		vector.ToArray().Should().Equal([0, 3, 6, 9]);
	}

	[Fact]
	public void VectorIntLinspace_IncludesEndpoint()
	{
		VectorInt vector = VectorInt.Linspace(Gpu, 0, 10, 4);

		vector.ToArray().Should().Equal([0, 3, 6, 10]);
	}

	[Fact]
	public void Vector_ZerosIP_KeepsLengthAndColumnsAndSyncs()
	{
		Vector vector = new(Gpu, [1f, 2f, 3f, 4f, 5f, 6f], columns: 3);

		vector.ZerosIP();

		vector.Length.Should().Be(6);
		vector.Columns.Should().Be(3);
		vector.Residence.Should().Be(Residence.InSync);
		vector.ToArray().Should().Equal(new float[6]);
	}

	[Fact]
	public void Vector_OnesIP_And_FillIP_ReplaceValuesKeepShape()
	{
		Vector ones = new(Gpu, [1f, 2f, 3f, 4f], columns: 2);
		Vector filled = new(Gpu, [1f, 2f, 3f, 4f], columns: 2);

		ones.OnesIP();
		filled.FillIP(-2.5f);

		ones.ToArray().Should().Equal([1f, 1f, 1f, 1f]);
		filled.ToArray().Should().Equal([-2.5f, -2.5f, -2.5f, -2.5f]);
		filled.Columns.Should().Be(2);
	}

	[Fact]
	public void Vector_ZerosIP_SyncFalse_LeavesCpuResidence()
	{
		Vector vector = new(Gpu, [1f, 2f, 3f]);

		FactoriesCore.ZerosInPlace(vector, sync: false);

		vector.Residence.Should().Be(Residence.Cpu);
		vector.ToArray().Should().Equal([0f, 0f, 0f]);
	}

	[Fact]
	public void Vector_InPlace_EmptyVector_Throws()
	{
		Vector vector = new(Gpu, Array.Empty<float>(), columns: 2, cache: false);

		Action act = () => vector.FillIP(7f);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Factories_RejectZeroLengthAndEmptyRanges()
	{
		Action[] factories =
		[
			() => Vector.Zeros(Gpu, 0),
			() => Vector.Ones(Gpu, 0),
			() => Vector.Fill(Gpu, 1f, 0),
			() => Vector.Random(Gpu, 0),
			() => Vector.RandomUniform(Gpu, 0, 0f, 1f),
			() => Vector.RandomNormal(Gpu, 0),
			() => Vector.Linspace(Gpu, 0f, 1f, 0),
			() => Vector.Arange(Gpu, 3f, 3f, 1f),
			() => VectorInt.Zeros(Gpu, 0),
			() => VectorInt.Ones(Gpu, 0),
			() => VectorInt.Fill(Gpu, 1, 0),
			() => VectorInt.Arange(Gpu, 2, 2, 1),
			() => VectorInt.Linspace(Gpu, 0, 1, 0),
			() => VectorInt.RandomUniform(Gpu, 0, 0, 5),
		];

		foreach (Action factory in factories)
			factory.Should().Throw<ArgumentException>();
	}

	[Fact]
	public void VectorInt_InPlace_KeepsLengthAndColumns()
	{
		VectorInt vector = new(Gpu, [1, 2, 3, 4], columns: 2);

		vector.ZerosIP();
		VectorInt ones = vector.OnesIP();
		VectorInt filled = ones.FillIP(5);

		filled.ToArray().Should().Equal([5, 5, 5, 5]);
		filled.Columns.Should().Be(2);
		filled.Length.Should().Be(4);
	}

	[Fact]
	public void Vector_Uniform_SameSeed_ProducesSameValues()
	{
		Vector first = Vector.RandomUniform(Gpu, 256, -2f, 3f, seed: 1234);
		Vector second = Vector.RandomUniform(Gpu, 256, -2f, 3f, seed: 1234);

		first.ToArray().Should().Equal(second.ToArray());
	}

	[Fact]
	public void Vector_Uniform_ValuesAreWithinHalfOpenBounds()
	{
		float[] values = Vector.RandomUniform(Gpu, 200_000, 0f, 1f, seed: 3).ToArray();

		values.Should().OnlyContain(value => value >= 0f && value < 1f);
	}

	[Fact]
	public void Vector_Uniform_Unseeded_HasRequestedShape()
	{
		Vector vector = Vector.RandomUniform(Gpu, 10, 0f, 1f, columns: 2);

		vector.Length.Should().Be(10);
		vector.Columns.Should().Be(2);
		vector.ToArray().Should().OnlyContain(value => value >= 0f && value < 1f);
	}

	[Theory]
	[InlineData(2f, 2f)]
	[InlineData(3f, 2f)]
	public void Vector_Uniform_RejectsNonIncreasingBounds(float minimum, float maximum)
	{
		Action act = () => Vector.RandomUniform(Gpu, 4, minimum, maximum, seed: 1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Vector_Uniform_NegativeLength_Throws()
	{
		Action act = () => Vector.RandomUniform(Gpu, -1, 0f, 1f, seed: 1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void VectorInt_Uniform_SameSeed_ProducesSameValuesWithinBounds()
	{
		VectorInt first = VectorInt.RandomUniform(Gpu, 256, -4, 7, seed: 1234);
		VectorInt second = VectorInt.RandomUniform(Gpu, 256, -4, 7, seed: 1234);

		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= -4 && value < 7);
	}

	[Fact]
	public void VectorInt_Uniform_CoversEveryValueInExclusiveRange()
	{
		int[] values = VectorInt.RandomUniform(Gpu, 1_000, 0, 3, seed: 5).ToArray();

		values.Distinct().Should().BeEquivalentTo([0, 1, 2]);
	}

	[Fact]
	public void VectorInt_Uniform_Unseeded_HasRequestedShape()
	{
		VectorInt vector = VectorInt.RandomUniform(Gpu, 10, 2, 9, columns: 5);

		vector.Length.Should().Be(10);
		vector.Columns.Should().Be(5);
		vector.ToArray().Should().OnlyContain(value => value >= 2 && value < 9);
	}

	[Theory]
	[InlineData(2, 2)]
	[InlineData(3, 2)]
	public void VectorInt_Uniform_RejectsNonIncreasingBounds(int minimum, int maximum)
	{
		Action act = () => VectorInt.RandomUniform(Gpu, 4, minimum, maximum, seed: 1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Random_IsHalfOpenAndSeeded()
	{
		float[] first = Vector.Random(Gpu, 1_000, seed: 3).ToArray();

		first.Should().Equal(Vector.Random(Gpu, 1_000, seed: 3).ToArray());
		first.Should().OnlyContain(value => value >= 0f && value < 1f);
	}

	[Fact]
	public void RandomNormal_SeededIsDeterministicForOddLength()
	{
		float[] first = Vector.RandomNormal(Gpu, 7, 1f, 2f, seed: 4).ToArray();

		first.Should().HaveCount(7);
		first.Should().Equal(Vector.RandomNormal(Gpu, 7, 1f, 2f, seed: 4).ToArray());
	}

	[Fact]
	public void RandomNormal_MomentsMatchParameters()
	{
		float[] values = Vector.RandomNormal(Gpu, 200_000, 3f, 2f, seed: 7).ToArray();
		double mean = values.Average();
		double stdDev = Math.Sqrt(values.Sum(value => (value - mean) * (value - mean)) / values.Length);

		mean.Should().BeInRange(2.98, 3.02);
		stdDev.Should().BeInRange(1.98, 2.02);
	}

	[Fact]
	public void RandomNormal_ZeroStdDevIsConstantMean()
	{
		Vector.RandomNormal(Gpu, 5, 4f, 0f, seed: 1).ToArray().Should().Equal(Enumerable.Repeat(4f, 5).ToArray());
	}

	[Fact]
	public void RandomNormal_NegativeStdDev_Throws()
	{
		Action act = () => Vector.RandomNormal(Gpu, 4, 0f, -1f, seed: 1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f)]
	[InlineData(0f, float.NaN)]
	[InlineData(float.NegativeInfinity, 1f)]
	[InlineData(0f, float.PositiveInfinity)]
	public void RandomUniform_NonFiniteOrNaNBound_Throws(float low, float high)
	{
		Action act = () => Vector.RandomUniform(Gpu, 4, low, high, seed: 1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f)]
	[InlineData(0f, float.PositiveInfinity)]
	public void RandomNormal_NonFiniteMeanOrStdDev_Throws(float mean, float stdDev)
	{
		Action act = () => Vector.RandomNormal(Gpu, 4, mean, stdDev, seed: 1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f, 3)]
	[InlineData(0f, float.NaN, 3)]
	[InlineData(float.NegativeInfinity, 1f, 3)]
	[InlineData(0f, float.PositiveInfinity, 3)]
	public void Linspace_NonFiniteBound_Throws(float start, float end, int steps)
	{
		Action act = () => Vector.Linspace(Gpu, start, end, steps);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f, 1f)]
	[InlineData(0f, float.PositiveInfinity, 1f)]
	[InlineData(0f, 1f, float.NaN)]
	[InlineData(0f, 1f, float.PositiveInfinity)]
	public void Arange_NonFiniteArgument_Throws(float start, float end, float interval)
	{
		Action act = () => Vector.Arange(Gpu, start, end, interval);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void RandomUniform_NeverReachesHighWhenRoundingWouldReachIt()
	{
		float high = MathF.BitIncrement(1f);

		float[] values = Vector.RandomUniform(Gpu, 10_000, 1f, high, seed: 3).ToArray();

		values.Should().OnlyContain(value => value >= 1f && value < high);
	}
}
