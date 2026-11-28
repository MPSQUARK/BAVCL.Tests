using BAVCL.Core.Fourier;

namespace BAVCL.Tests.Core.Fourier;

public sealed class FftPlanTests
{
	[Fact]
	public void Impulse_ProducesUnitSpectrum()
	{
		FftComplex[] input = [new(1, 0), new(0, 0), new(0, 0), new(0, 0)];
		FftComplex[] output = Transform(input);

		output.Should().AllSatisfy(value => value.Real.Should().BeApproximately(1, 1e-5f));
		output.Should().AllSatisfy(value => value.Imaginary.Should().BeApproximately(0, 1e-5f));
	}

	[Fact]
	public void Constant_HasOnlyDcComponent()
	{
		FftComplex[] output = Transform(Enumerable.Repeat(new FftComplex(2, 0), 8).ToArray());

		output[0].Real.Should().BeApproximately(16, 1e-4f);
		output.Skip(1).Should().OnlyContain(value => MathF.Abs(value.Real) < 1e-4f);
		output.Skip(1).Should().OnlyContain(value => MathF.Abs(value.Imaginary) < 1e-4f);
	}

	[Fact]
	public void Sinusoid_HasExpectedConjugatePeaks()
	{
		const int length = 16;
		const int frequency = 3;
		FftComplex[] input = Enumerable.Range(0, length)
			.Select(index => new FftComplex(MathF.Sin(2 * MathF.PI * frequency * index / length), 0))
			.ToArray();

		FftComplex[] output = Transform(input);

		MathF.Abs(output[frequency].Imaginary).Should().BeGreaterThan(7.9f);
		MathF.Abs(output[length - frequency].Imaginary).Should().BeGreaterThan(7.9f);
	}

	[Theory]
	[InlineData(2)]
	[InlineData(3)]
	[InlineData(5)]
	[InlineData(12)]
	[InlineData(35)]
	public void SupportedRadixLengths_SelectMixedRadix(int length)
	{
		FftPlan plan = FftPlan.Create(length);

		plan.Algorithm.Should().Be(FftAlgorithm.MixedRadix);
		RoundTrip(length);
	}

	[Fact]
	public void PrimeLength_SelectsBluesteinAndMatchesReference()
	{
		const int length = 11;
		FftComplex[] input = Enumerable.Range(0, length)
			.Select(index => new FftComplex(index - 3, 0.25f * index))
			.ToArray();
		FftComplex[] actual = Transform(input);
		FftComplex[] expected = DirectTransform(input, inverse: false);

		FftPlan.Create(length).Algorithm.Should().Be(FftAlgorithm.Bluestein);
		AssertClose(actual, expected);
	}

	[Fact]
	public void Inverse_UsesOneOverNNormalization()
	{
		const int length = 7;
		FftComplex[] input = Enumerable.Range(0, length)
			.Select(index => new FftComplex(MathF.Cos(index), MathF.Sin(index)))
			.ToArray();
		FftPlan plan = FftPlan.Create(length);
		FftComplex[] spectrum = new FftComplex[length];
		FftComplex[] roundTrip = new FftComplex[length];

		plan.Transform(input, spectrum);
		plan.Transform(spectrum, roundTrip, inverse: true);

		AssertClose(roundTrip, input);
	}

	[Fact]
	public void LengthOne_IsIdentity()
	{
		FftComplex[] input = [new(3.5f, -2.25f)];
		FftComplex[] output = Transform(input);

		output.Should().ContainSingle().Which.Should().Be(input[0]);
	}

	[Theory]
	[InlineData(11)]
	[InlineData(22)]
	[InlineData(26)]
	[InlineData(33)]
	public void UnsupportedFactors_SelectBluestein(int length)
	{
		FftPlan.Create(length).Algorithm.Should().Be(FftAlgorithm.Bluestein);
		RoundTrip(length);
	}

	[Theory]
	[InlineData(2)]
	[InlineData(3)]
	[InlineData(12)]
	[InlineData(35)]
	[InlineData(72)]
	public void MixedRadix_MatchesIndependentReference(int length)
	{
		FftComplex[] input = Enumerable.Range(0, length)
			.Select(index => new FftComplex(
				MathF.Sin(index * 0.37f) + index * 0.01f,
				MathF.Cos(index * 0.19f) - index * 0.02f))
			.ToArray();

		AssertClose(Transform(input), DirectTransform(input, inverse: false));
	}

	[Fact]
	public void Transform_AllowsExactAliasing()
	{
		FftComplex[] values = Enumerable.Range(0, 11)
			.Select(index => new FftComplex(index, -index * 0.5f))
			.ToArray();
		FftComplex[] expected = DirectTransform(values, inverse: false);

		FftPlan.Create(values.Length).Transform(values, values);

		AssertClose(values, expected);
	}

	[Fact]
	public void TwoDimensions_AreSeparableAcrossRowsAndColumns()
	{
		const int rows = 3;
		const int columns = 4;
		FftComplex[] input = Enumerable.Range(0, rows * columns)
			.Select(index => new FftComplex(index, -index * 0.5f))
			.ToArray();
		FftComplex[] actual = new FftComplex[input.Length];
		FftComplex[] expected = DirectTwoDimensionalTransform(input, rows, columns);

		new FftPlan2D(rows, columns).Transform(input, actual);

		AssertClose(actual, expected);
	}

	[Fact]
	public void TwoDimensions_AllowsExactAliasingAndInverseRoundTrip()
	{
		FftComplex[] input = Enumerable.Range(0, 15)
			.Select(index => new FftComplex(MathF.Sin(index), MathF.Cos(index * 0.2f)))
			.ToArray();
		FftComplex[] expected = input.ToArray();
		FftPlan2D plan = new(3, 5);

		plan.Transform(input, input);
		plan.Transform(input, input, inverse: true);

		AssertClose(input, expected);
	}

	[Fact]
	public void MismatchedLayout_ThrowsBeforeExecution()
	{
		FftPlan plan = FftPlan.Create(4);

		((Action)(() => plan.Transform(new FftComplex[3], new FftComplex[4])))
			.Should().Throw<ArgumentException>();
		((Action)(() => plan.Transform(new FftComplex[4], new FftComplex[3])))
			.Should().Throw<ArgumentException>();
		((Action)(() => new FftPlan2D(0, 4)))
			.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void OversizedPlans_ThrowArgumentOutOfRange()
	{
		((Action)(() => FftPlan.Create(int.MaxValue)))
			.Should().Throw<ArgumentOutOfRangeException>();
		((Action)(() => new FftPlan2D(int.MaxValue, 2)))
			.Should().Throw<ArgumentOutOfRangeException>();
	}

	private static FftComplex[] Transform(FftComplex[] input)
	{
		FftComplex[] output = new FftComplex[input.Length];
		FftPlan.Create(input.Length).Transform(input, output);
		return output;
	}

	private static void RoundTrip(int length)
	{
		FftComplex[] input = Enumerable.Range(0, length)
			.Select(index => new FftComplex(MathF.Sin(index), MathF.Cos(index * 0.3f)))
			.ToArray();
		FftComplex[] output = new FftComplex[length];
		FftComplex[] roundTrip = new FftComplex[length];
		FftPlan plan = FftPlan.Create(length);

		plan.Transform(input, output);
		plan.Transform(output, roundTrip, inverse: true);

		AssertClose(roundTrip, input);
	}

	private static FftComplex[] DirectTransform(FftComplex[] input, bool inverse)
	{
		FftComplex[] output = new FftComplex[input.Length];
		for (int frequency = 0; frequency < input.Length; frequency++)
			for (int index = 0; index < input.Length; index++)
			{
				float angle = 2 * MathF.PI * frequency * index / input.Length;
				if (!inverse)
					angle = -angle;
				FftComplex twiddle = new(MathF.Cos(angle), MathF.Sin(angle));
				output[frequency] += input[index] * twiddle;
			}
		return output;
	}

	private static FftComplex[] DirectTwoDimensionalTransform(FftComplex[] input, int rows, int columns)
	{
		FftComplex[] rowTransformed = new FftComplex[input.Length];
		for (int row = 0; row < rows; row++)
			DirectTransform(input.AsSpan(row * columns, columns).ToArray(), false)
				.CopyTo(rowTransformed, row * columns);

		FftComplex[] output = new FftComplex[input.Length];
		for (int column = 0; column < columns; column++)
		{
			FftComplex[] values = new FftComplex[rows];
			for (int row = 0; row < rows; row++)
				values[row] = rowTransformed[row * columns + column];
			FftComplex[] transformed = DirectTransform(values, false);
			for (int row = 0; row < rows; row++)
				output[row * columns + column] = transformed[row];
		}
		return output;
	}

	private static void AssertClose(FftComplex[] actual, FftComplex[] expected)
	{
		actual.Length.Should().Be(expected.Length);
		for (int index = 0; index < actual.Length; index++)
		{
			actual[index].Real.Should().BeApproximately(expected[index].Real, 2e-3f);
			actual[index].Imaginary.Should().BeApproximately(expected[index].Imaginary, 2e-3f);
		}
	}
}
