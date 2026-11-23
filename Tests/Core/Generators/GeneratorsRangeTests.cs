using BAVCL.Modules.Generators;

namespace BAVCL.Tests.Core.GeneratorsTests;

/// <summary>
/// Host Arange and Linspace contract. An arange holds <c>ceil((end - start) / interval)</c> samples, computed in the
/// argument type. Integer results are checked against an exact reference.
/// </summary>
public class GeneratorsRangeTests
{
	[Fact]
	public void Arange_Float_ExactQuotient_ExcludesEnd()
	{
		// 0.3f / 0.1f is exactly 3 in float, so the end is not a sample.
		GeneratorsModule.Arange(0f, 0.3f, 0.1f).Should().Equal([0f, 0.1f, 0.2f]);
	}

	[Fact]
	public void Arange_Double_CeilingCountKeepsSampleRoundingOntoEnd()
	{
		// 0.3 / 0.1 rounds up to 3.0000000000000004, so four samples; the last is 1.3000000000000003.
		double[] values = GeneratorsModule.Arange(1.0, 1.3, 0.1);

		values.Should().HaveCount(4);
		values[2].Should().BeApproximately(1.2, 1e-15);
		values[3].Should().BeApproximately(1.3, 1e-12);
	}

	[Fact]
	public void Arange_Float_UnitStepToOneCountsTen()
	{
		GeneratorsModule.Arange(0f, 1f, 0.1f).Should().HaveCount(10);
	}

	[Theory]
	[InlineData(0, 4, 2, new[] { 0, 2 })]
	[InlineData(0, 5, 2, new[] { 0, 2, 4 })]
	[InlineData(5, 0, 2, new[] { 5, 3, 1 })]
	[InlineData(5, 0, -2, new[] { 5, 3, 1 })]
	[InlineData(0, -4, -1, new[] { 0, -1, -2, -3 })]
	[InlineData(0, -4, 1, new[] { 0, -1, -2, -3 })]
	[InlineData(0, 4, -1, new int[0])]
	[InlineData(0, 4, 1, new[] { 0, 1, 2, 3 })]
	[InlineData(3, 3, 1, new int[0])]
	[InlineData(3, 3, -1, new int[0])]
	public void Arange_Int_FollowsDirectionRules(int start, int end, int interval, int[] expected)
	{
		GeneratorsModule.Arange(start, end, interval).Should().Equal(expected);
	}

	[Fact]
	public void Arange_Int_NearMaximum_DoesNotOverflow()
	{
		GeneratorsModule.Arange(int.MaxValue - 10, int.MaxValue, 4).Should().Equal([int.MaxValue - 10, int.MaxValue - 6, int.MaxValue - 2]);
	}

	[Fact]
	public void Arange_Int_NearMinimumDescending_DoesNotOverflow()
	{
		GeneratorsModule.Arange(int.MinValue + 10, int.MinValue, 4).Should().Equal([int.MinValue + 10, int.MinValue + 6, int.MinValue + 2]);
	}

	[Fact]
	public void Arange_Int_CountBeyondArrayLimit_Throws()
	{
		Action act = () => GeneratorsModule.Arange(int.MinValue, int.MaxValue, 1);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Arange_Int_WideStep_StepsAcrossTheFullRange()
	{
		GeneratorsModule.Arange(int.MinValue, 0, int.MaxValue).Should().Equal([int.MinValue, -1]);
		GeneratorsModule.Arange(int.MinValue, int.MaxValue, int.MaxValue).Should().Equal([int.MinValue, -1, int.MaxValue - 1]);
	}

	[Fact]
	public void Arange_Int_MatchesExactReferenceOnRandomRanges()
	{
		var random = new Random(7);
		for (int trial = 0; trial < 400; trial++)
		{
			int start = random.Next(-40, 41);
			int end = random.Next(-40, 41);
			int interval = random.Next(-7, 8);
			if (interval == 0)
				continue;

			GeneratorsModule.Arange(start, end, interval).Should().Equal(ReferenceArange(start, end, interval), $"({start}, {end}, {interval})");
		}
	}

	[Fact]
	public void Arange_Float_SamplesFollowCeilingCountAndStepFormula()
	{
		var random = new Random(13);
		for (int trial = 0; trial < 500; trial++)
		{
			float start = (float)(random.NextDouble() * 20 - 10);
			float end = (float)(random.NextDouble() * 20 - 10);
			float interval = (float)(0.05 + random.NextDouble() * 0.95) * (random.Next(2) == 0 ? 1 : -1);

			float step = end < start && interval > 0f ? -interval : interval;
			int expectedCount = (int)MathF.Max(0f, MathF.Ceiling((end - start) / step));
			float[] values = GeneratorsModule.Arange(start, end, interval);

			values.Should().HaveCount(expectedCount, $"({start}, {end}, {interval})");
			for (int i = 0; i < values.Length; i++)
				values[i].Should().Be(start + i * step, $"sample {i} of ({start}, {end}, {interval})");
		}
	}

	[Fact]
	public void Arange_Float_AscendingWithNegativeInterval_IsEmpty()
	{
		GeneratorsModule.Arange(0f, 4f, -1f).Should().BeEmpty();
	}

	[Theory]
	[InlineData(float.NaN, 1f, 1f)]
	[InlineData(0f, float.PositiveInfinity, 1f)]
	[InlineData(0f, 1f, float.NaN)]
	[InlineData(0f, 1f, 0f)]
	public void Arange_Float_InvalidArguments_Throw(float start, float end, float interval)
	{
		Action act = () => GeneratorsModule.Arange(start, end, interval);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(double.NaN, 1d, 1d)]
	[InlineData(0d, double.NegativeInfinity, 1d)]
	[InlineData(0d, 1d, 0d)]
	public void Arange_Double_InvalidArguments_Throw(double start, double end, double interval)
	{
		Action act = () => GeneratorsModule.Arange(start, end, interval);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Arange_Int_ZeroInterval_Throws()
	{
		Action act = () => GeneratorsModule.Arange(0, 4, 0);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Arange_ValidatesWhenCalled()
	{
		// The arrays are built on the call, so invalid arguments throw without any further step.
		Action act = () => GeneratorsModule.Arange(0f, float.NaN, 1f);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Linspace_Int_ReturnsTruncatedInteriorAndExactEndpoints()
	{
		GeneratorsModule.Linspace(0, 10, 4).Should().Equal([0, 3, 6, 10]);
	}

	[Fact]
	public void Linspace_Int_TruncatesNegativeInteriorTowardZero()
	{
		GeneratorsModule.Linspace(-5, 0, 4).Should().Equal([-5, -3, -1, 0]);
	}

	[Fact]
	public void Linspace_Int_Descending_IsReversed()
	{
		GeneratorsModule.Linspace(10, 0, 3).Should().Equal([10, 5, 0]);
	}

	[Fact]
	public void Linspace_Int_FullRange_TruncatesMiddleTowardZero()
	{
		GeneratorsModule.Linspace(int.MinValue, int.MaxValue, 3).Should().Equal([int.MinValue, 0, int.MaxValue]);
	}

	[Fact]
	public void Linspace_Float_EndpointsAreExact()
	{
		float[] values = GeneratorsModule.Linspace(0.1f, 0.7f, 7);

		values[0].Should().Be(0.1f);
		values[6].Should().Be(0.7f);
	}

	[Fact]
	public void Linspace_Float_Descending_IsReversed()
	{
		GeneratorsModule.Linspace(1f, 0f, 3).Should().Equal([1f, 0.5f, 0f]);
	}

	[Fact]
	public void Linspace_Double_ReturnsEvenlySpacedValuesWithExactEndpoints()
	{
		double[] values = GeneratorsModule.Linspace(0d, 1d, 11);

		values[0].Should().Be(0d);
		values[10].Should().Be(1d);
		for (int i = 0; i < values.Length; i++)
			values[i].Should().BeApproximately(i / 10d, 1e-15);
	}

	[Theory]
	[InlineData(0)]
	[InlineData(1)]
	[InlineData(2)]
	public void Linspace_SmallCounts_KeepEndpoints(int num)
	{
		int[] values = GeneratorsModule.Linspace(-7, 9, num);

		values.Should().HaveCount(num);
		if (num > 0)
			values[0].Should().Be(-7);
		if (num > 1)
			values[^1].Should().Be(9);
	}

	[Fact]
	public void Linspace_Float_ZeroPoints_ReturnsEmpty()
	{
		GeneratorsModule.Linspace(0f, 1f, 0).Should().BeEmpty();
	}

	[Theory]
	[InlineData(float.NaN, 1f)]
	[InlineData(0f, float.NegativeInfinity)]
	public void Linspace_Float_NonFiniteBound_Throws(float start, float end)
	{
		Action act = () => GeneratorsModule.Linspace(start, end, 3);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Linspace_NegativeCount_Throws()
	{
		Action intCount = () => GeneratorsModule.Linspace(0, 1, -1);
		Action floatCount = () => GeneratorsModule.Linspace(0f, 1f, -1);

		intCount.Should().Throw<ArgumentOutOfRangeException>();
		floatCount.Should().Throw<ArgumentOutOfRangeException>();
	}

	/// <summary>
	/// Exact reference for integer ranges: the samples <c>start + k * step</c> strictly before the end, with a range
	/// that ends below its start travelling by the magnitude of the interval.
	/// </summary>
	static int[] ReferenceArange(int start, int end, int interval)
	{
		var samples = new List<int>();
		if (end < start)
		{
			for (long value = start; value > end; value -= Math.Abs((long)interval))
				samples.Add((int)value);
		}
		else if (interval > 0)
		{
			for (long value = start; value < end; value += interval)
				samples.Add((int)value);
		}
		return samples.ToArray();
	}
}
