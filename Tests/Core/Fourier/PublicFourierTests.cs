using BAVCL.Modules.Fourier;
using BAVCL.Tests.Helpers;

namespace BAVCL.Tests.Core.Fourier;

public sealed class PublicFourierTests(GpuTestFixture fixture) : IClassFixture<GpuTestFixture>
{
	[Theory]
	[InlineData(2)]
	[InlineData(3)]
	[InlineData(12)]
	[InlineData(35)]
	[InlineData(11)]
	public void Vector_FftRoundTripsAgainstRealReference(int length)
	{
		Vector input = new(fixture.Gpu,
			Enumerable.Range(0, length).Select(i => MathF.Sin(i * 0.31f) + i * 0.02f).ToArray());
		FftResult spectrum = input.Fft();
		Vector output = spectrum.Ifft();

		AssertClose(output.RetrieveReadOnlySpan(), input.RetrieveReadOnlySpan());
	}

	[Fact]
	public void VectorInt_FftProducesIndependentSplitOutputs()
	{
		VectorInt input = new(fixture.Gpu, [1, 2, 3, 4, 5]);
		FftResult spectrum = input.Fft();

		spectrum.Real.Length.Should().Be(5);
		spectrum.Imaginary.Length.Should().Be(5);
		spectrum.Real.RetrieveReadOnlySpan()[0].Should().BeApproximately(15f, 1e-4f);
	}

	[Fact]
	public void FftX_MatchesCpuAndSupportsTwoDimensions()
	{
		Vector input = new(fixture.Gpu, [1f, 2f, 3f, 4f, 5f, 6f], columns: 3);
		FftResult cpu = input.Fft();
		FftResult gpu = input.FftX();

		AssertClose(gpu.Real.RetrieveReadOnlySpan(), cpu.Real.RetrieveReadOnlySpan());
		AssertClose(gpu.Imaginary.RetrieveReadOnlySpan(), cpu.Imaginary.RetrieveReadOnlySpan());
	}

	[Theory]
	[InlineData(5)]
	[InlineData(11)]
	public void FftX_OneDimensionalPrimeLengthsMatchCpu(int length)
	{
		Vector input = new(fixture.Gpu,
			Enumerable.Range(0, length).Select(index => MathF.Sin(index * 0.23f)).ToArray());

		FftResult cpu = input.Fft();
		FftResult gpu = input.FftX();

		AssertClose(gpu.Real.RetrieveReadOnlySpan(), cpu.Real.RetrieveReadOnlySpan());
		AssertClose(gpu.Imaginary.RetrieveReadOnlySpan(), cpu.Imaginary.RetrieveReadOnlySpan());
	}

	[Fact]
	public void VectorInt_FftX_TwoDimensionsMatchesCpu()
	{
		VectorInt input = new(fixture.Gpu, [1, -2, 3, 4, -5, 6], columns: 3);

		FftResult cpu = input.Fft();
		FftResult gpu = input.FftX();

		AssertClose(gpu.Real.RetrieveReadOnlySpan(), cpu.Real.RetrieveReadOnlySpan());
		AssertClose(gpu.Imaginary.RetrieveReadOnlySpan(), cpu.Imaginary.RetrieveReadOnlySpan());
	}

	[Fact]
	public void FftResult_RejectsInvalidPartContracts()
	{
		Vector real = new(fixture.Gpu, [1f, 2f, 3f]);
		Vector mismatchedShape = new(fixture.Gpu, [1f, 2f], columns: 1);
		Vector nonRectangular = new(fixture.Gpu, [1f, 2f, 3f], columns: 2);

		((Action)(() => new FftResult(real, mismatchedShape)))
			.Should().Throw<ArgumentException>();
		((Action)(() => new FftResult(real, nonRectangular)))
			.Should().Throw<ArgumentException>();
	}

	[Fact]
	public void EmptyInputIsRejected()
	{
		((Action)(() => new Vector(fixture.Gpu, 0).Fft()))
			.Should().Throw<ArgumentOutOfRangeException>();
	}

	private static void AssertClose(ReadOnlySpan<float> actual, ReadOnlySpan<float> expected)
	{
		actual.Length.Should().Be(expected.Length);
		for (int i = 0; i < actual.Length; i++)
			MathF.Abs(actual[i] - expected[i]).Should().BeLessThan(2e-3f);
	}
}
