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
		Vector vector = Vector.Zeros(length, gpu: Gpu);

		vector.Length.Should().Be(length);
		vector.ToArray().Should().Equal(new float[length]);
	}

	[Fact]
	public void Zeros_KeepsColumns()
	{
		Vector vector = Vector.Zeros(6, columns: 3, gpu: Gpu);

		vector.Columns.Should().Be(3);
		vector.Length.Should().Be(6);
	}

	[Fact]
	public void Zeros_NegativeLength_Throws()
	{
		Action act = () => Vector.Zeros(-1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(5)]
	public void Ones_ReturnsOneFilledVectorOfRequestedLength(int length)
	{
		Vector vector = Vector.Ones(length, gpu: Gpu);

		vector.ToArray().Should().Equal(Enumerable.Repeat(1f, length).ToArray());
	}

	[Fact]
	public void Fill_ReturnsConstantAndKeepsColumns()
	{
		Vector vector = Vector.Fill(3.5f, 6, columns: 2, gpu: Gpu);

		vector.Columns.Should().Be(2);
		vector.ToArray().Should().Equal(Enumerable.Repeat(3.5f, 6).ToArray());
	}

	[Fact]
	public void Fill_CacheFalse_StaysOnCpu()
	{
		Vector vector = Vector.Fill(2f, 4, upload: Upload.Defer, gpu: Gpu);

		vector.Residence.Should().Be(Residence.Cpu);
		vector.ToArray().Should().Equal([2f, 2f, 2f, 2f]);
	}

	[Fact]
	public void Fill_DefaultCache_IsSyncedToGpu()
	{
		Vector vector = Vector.Fill(2f, 4, gpu: Gpu);

		vector.Residence.Should().Be(Residence.InSync);
	}

	[Fact]
	public void Vector3Zeros_And_Fill_UseFloatLength()
	{
		var zeros = BAVCL.Geometric.Vector3.Zeros(6, gpu: Gpu);
		var filled = BAVCL.Geometric.Vector3.Fill(1.5f, 6, gpu: Gpu);

		zeros.Length.Should().Be(6);
		zeros.ToArray().Should().Equal(new float[6]);
		filled.ToArray().Should().Equal(Enumerable.Repeat(1.5f, 6).ToArray());
	}

	[Theory]
	[InlineData(4)]
	public void VectorIntZeros_And_Ones_ReturnRequestedLength(int length)
	{
		VectorInt zeros = VectorInt.Zeros(length, gpu: Gpu);
		VectorInt ones = VectorInt.Ones(length, gpu: Gpu);

		zeros.ToArray().Should().Equal(new int[length]);
		ones.ToArray().Should().Equal(Enumerable.Repeat(1, length).ToArray());
	}

	[Fact]
	public void VectorIntFill_KeepsColumnsAndValue()
	{
		VectorInt vector = VectorInt.Fill(9, 6, columns: 3, gpu: Gpu);

		vector.Columns.Should().Be(3);
		vector.ToArray().Should().Equal(Enumerable.Repeat(9, 6).ToArray());
	}

	[Fact]
	public void VectorIntFill_CacheFalse_StaysOnCpu()
	{
		VectorInt vector = VectorInt.Fill(9, 3, upload: Upload.Defer, gpu: Gpu);

		vector.Residence.Should().Be(Residence.Cpu);
	}

	[Fact]
	public void Arange_CacheFalse_StaysOnCpuWithHalfOpenValues()
	{
		Vector vector = Vector.Arange(0f, 6f, 2f, upload: Upload.Defer, gpu: Gpu);

		vector.Residence.Should().Be(Residence.Cpu);
		vector.ToArray().Should().Equal([0f, 2f, 4f]);
	}

	[Fact]
	public void Linspace_KeepsColumns()
	{
		Vector vector = Vector.Linspace(0f, 1f, 4, columns: 2, gpu: Gpu);

		vector.Columns.Should().Be(2);
		vector.ToArray().ShouldBeCloseTo([0f, 1f / 3f, 2f / 3f, 1f]);
	}

	[Fact]
	public void VectorIntArange_IsHalfOpenAndCpuComputed()
	{
		VectorInt vector = VectorInt.Arange(0, 10, 3, gpu: Gpu);

		vector.ToArray().Should().Equal([0, 3, 6, 9]);
	}

	[Fact]
	public void VectorIntLinspace_IncludesEndpoint()
	{
		VectorInt vector = VectorInt.Linspace(0, 10, 4, gpu: Gpu);

		vector.ToArray().Should().Equal([0, 3, 6, 10]);
	}

	[Fact]
	public void Vector_ZerosIP_KeepsLengthAndColumnsAndSyncs()
	{
		Vector vector = new([1f, 2f, 3f, 4f, 5f, 6f], columns: 3, gpu: Gpu);

		vector.ZerosIP();

		vector.Length.Should().Be(6);
		vector.Columns.Should().Be(3);
		vector.Residence.Should().Be(Residence.InSync);
		vector.ToArray().Should().Equal(new float[6]);
	}

	[Fact]
	public void Vector_OnesIP_And_FillIP_ReplaceValuesKeepShape()
	{
		Vector ones = new([1f, 2f, 3f, 4f], columns: 2, gpu: Gpu);
		Vector filled = new([1f, 2f, 3f, 4f], columns: 2, gpu: Gpu);

		ones.OnesIP();
		filled.FillIP(-2.5f);

		ones.ToArray().Should().Equal([1f, 1f, 1f, 1f]);
		filled.ToArray().Should().Equal([-2.5f, -2.5f, -2.5f, -2.5f]);
		filled.Columns.Should().Be(2);
	}

	[Fact]
	public void Vector_ZerosIP_SyncFalse_LeavesCpuResidence()
	{
		Vector vector = new([1f, 2f, 3f], gpu: Gpu);

		FactoriesCore.ZerosInPlace(vector, Upload.Defer);

		vector.Residence.Should().Be(Residence.Cpu);
		vector.ToArray().Should().Equal([0f, 0f, 0f]);
	}

	[Fact]
	public void Vector_InPlace_EmptyVector_Throws()
	{
		Vector vector = new(Array.Empty<float>(), columns: 2, upload: Upload.Defer, gpu: Gpu);

		Action act = () => vector.FillIP(7f);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Factories_RejectZeroLengthAndEmptyRanges()
	{
		Action[] factories =
		[
			() => Vector.Zeros(0, gpu: Gpu),
			() => Vector.Ones(0, gpu: Gpu),
			() => Vector.Fill(1f, 0, gpu: Gpu),
			() => Vector.Random(0, gpu: Gpu),
			() => Vector.RandomUniform(0, 0f, 1f, gpu: Gpu),
			() => Vector.RandomNormal(0, gpu: Gpu),
			() => Vector.Linspace(0f, 1f, 0, gpu: Gpu),
			() => Vector.Arange(3f, 3f, 1f, gpu: Gpu),
			() => VectorInt.Zeros(0, gpu: Gpu),
			() => VectorInt.Ones(0, gpu: Gpu),
			() => VectorInt.Fill(1, 0, gpu: Gpu),
			() => VectorInt.Arange(2, 2, 1, gpu: Gpu),
			() => VectorInt.Linspace(0, 1, 0, gpu: Gpu),
			() => VectorInt.RandomUniform(0, 0, 5, gpu: Gpu),
		];

		foreach (Action factory in factories)
			factory.Should().Throw<ArgumentException>();
	}

	[Fact]
	public void VectorInt_InPlace_KeepsLengthAndColumns()
	{
		VectorInt vector = new([1, 2, 3, 4], columns: 2, gpu: Gpu);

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
		Vector first = Vector.RandomUniform(256, -2f, 3f, seed: 1234, gpu: Gpu);
		Vector second = Vector.RandomUniform(256, -2f, 3f, seed: 1234, gpu: Gpu);

		first.ToArray().Should().Equal(second.ToArray());
	}

	[Fact]
	public void Vector_Uniform_ValuesAreWithinHalfOpenBounds()
	{
		float[] values = Vector.RandomUniform(200_000, 0f, 1f, seed: 3, gpu: Gpu).ToArray();

		values.Should().OnlyContain(value => value >= 0f && value < 1f);
	}

	[Fact]
	public void Vector_Uniform_Unseeded_HasRequestedShape()
	{
		Vector vector = Vector.RandomUniform(10, 0f, 1f, columns: 2, gpu: Gpu);

		vector.Length.Should().Be(10);
		vector.Columns.Should().Be(2);
		vector.ToArray().Should().OnlyContain(value => value >= 0f && value < 1f);
	}

	[Theory]
	[InlineData(2f, 2f)]
	[InlineData(3f, 2f)]
	public void Vector_Uniform_RejectsNonIncreasingBounds(float minimum, float maximum)
	{
		Action act = () => Vector.RandomUniform(4, minimum, maximum, seed: 1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Vector_Uniform_NegativeLength_Throws()
	{
		Action act = () => Vector.RandomUniform(-1, 0f, 1f, seed: 1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void VectorInt_Uniform_SameSeed_ProducesSameValuesWithinBounds()
	{
		VectorInt first = VectorInt.RandomUniform(256, -4, 7, seed: 1234, gpu: Gpu);
		VectorInt second = VectorInt.RandomUniform(256, -4, 7, seed: 1234, gpu: Gpu);

		first.ToArray().Should().Equal(second.ToArray());
		first.ToArray().Should().OnlyContain(value => value >= -4 && value < 7);
	}

	[Fact]
	public void VectorInt_Uniform_CoversEveryValueInExclusiveRange()
	{
		int[] values = VectorInt.RandomUniform(1_000, 0, 3, seed: 5, gpu: Gpu).ToArray();

		values.Distinct().Should().BeEquivalentTo([0, 1, 2]);
	}

	[Fact]
	public void VectorInt_Uniform_Unseeded_HasRequestedShape()
	{
		VectorInt vector = VectorInt.RandomUniform(10, 2, 9, columns: 5, gpu: Gpu);

		vector.Length.Should().Be(10);
		vector.Columns.Should().Be(5);
		vector.ToArray().Should().OnlyContain(value => value >= 2 && value < 9);
	}

	[Theory]
	[InlineData(2, 2)]
	[InlineData(3, 2)]
	public void VectorInt_Uniform_RejectsNonIncreasingBounds(int minimum, int maximum)
	{
		Action act = () => VectorInt.RandomUniform(4, minimum, maximum, seed: 1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Random_IsHalfOpenAndSeeded()
	{
		float[] first = Vector.Random(1_000, seed: 3, gpu: Gpu).ToArray();

		first.Should().Equal(Vector.Random(1_000, seed: 3, gpu: Gpu).ToArray());
		first.Should().OnlyContain(value => value >= 0f && value < 1f);
	}

	[Fact]
	public void RandomNormal_SeededIsDeterministicForOddLength()
	{
		float[] first = Vector.RandomNormal(7, 1f, 2f, seed: 4, gpu: Gpu).ToArray();

		first.Should().HaveCount(7);
		first.Should().Equal(Vector.RandomNormal(7, 1f, 2f, seed: 4, gpu: Gpu).ToArray());
	}

	[Fact]
	public void RandomNormal_MomentsMatchParameters()
	{
		float[] values = Vector.RandomNormal(200_000, 3f, 2f, seed: 7, gpu: Gpu).ToArray();
		double mean = values.Average();
		double stdDev = Math.Sqrt(values.Sum(value => (value - mean) * (value - mean)) / values.Length);

		mean.Should().BeInRange(2.98, 3.02);
		stdDev.Should().BeInRange(1.98, 2.02);
	}

	[Fact]
	public void RandomNormal_ZeroStdDevIsConstantMean()
	{
		Vector.RandomNormal(5, 4f, 0f, seed: 1, gpu: Gpu).ToArray().Should().Equal(Enumerable.Repeat(4f, 5).ToArray());
	}

	[Fact]
	public void RandomNormal_NegativeStdDev_Throws()
	{
		Action act = () => Vector.RandomNormal(4, 0f, -1f, seed: 1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f)]
	[InlineData(0f, float.NaN)]
	[InlineData(float.NegativeInfinity, 1f)]
	[InlineData(0f, float.PositiveInfinity)]
	public void RandomUniform_NonFiniteOrNaNBound_Throws(float low, float high)
	{
		Action act = () => Vector.RandomUniform(4, low, high, seed: 1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f)]
	[InlineData(0f, float.PositiveInfinity)]
	public void RandomNormal_NonFiniteMeanOrStdDev_Throws(float mean, float stdDev)
	{
		Action act = () => Vector.RandomNormal(4, mean, stdDev, seed: 1, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f, 3)]
	[InlineData(0f, float.NaN, 3)]
	[InlineData(float.NegativeInfinity, 1f, 3)]
	[InlineData(0f, float.PositiveInfinity, 3)]
	public void Linspace_NonFiniteBound_Throws(float start, float end, int steps)
	{
		Action act = () => Vector.Linspace(start, end, steps, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f, 1f)]
	[InlineData(0f, float.PositiveInfinity, 1f)]
	[InlineData(0f, 1f, float.NaN)]
	[InlineData(0f, 1f, float.PositiveInfinity)]
	public void Arange_NonFiniteArgument_Throws(float start, float end, float interval)
	{
		Action act = () => Vector.Arange(start, end, interval, gpu: Gpu);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void RandomUniform_NeverReachesHighWhenRoundingWouldReachIt()
	{
		float high = MathF.BitIncrement(1f);

		float[] values = Vector.RandomUniform(10_000, 1f, high, seed: 3, gpu: Gpu).ToArray();

		values.Should().OnlyContain(value => value >= 1f && value < high);
	}
}
