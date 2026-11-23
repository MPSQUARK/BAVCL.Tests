using BAVCL.Modules.Generators;

namespace BAVCL.Tests.Core.GeneratorsTests;

public class GeneratorsTests
{
	[Fact]
	public void Arange_Int_ReturnsExpectedSequence()
	{
		var values = GeneratorsModule.Arange(0, 4, 1);

		values.Should().Equal([0, 1, 2, 3]);
	}

	[Theory]
	[InlineData(float.NaN, 1f, 1f)]
	[InlineData(0f, float.PositiveInfinity, 1f)]
	[InlineData(0f, 1f, float.NaN)]
	public void Arange_NonFiniteFloatArgument_Throws(float start, float end, float interval)
	{
		Action act = () => GeneratorsModule.Arange(start, end, interval);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Theory]
	[InlineData(float.NaN, 1f)]
	[InlineData(0f, float.NegativeInfinity)]
	public void Linspace_NonFiniteFloatBound_Throws(float start, float end)
	{
		Action act = () => GeneratorsModule.Linspace(start, end, 3);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Arange_Double_NegativeRangeWithPositiveStep_AdjustsStep()
	{
		var values = GeneratorsModule.Arange(0d, -4d, 1d);

		values.Should().Equal([0d, -1d, -2d, -3d]);
	}

	[Fact]
	public void Linspace_Int_IncludesBothEndpoints()
	{
		var values = GeneratorsModule.Linspace(0, 8, 5);

		values.Should().HaveCount(5);
		values[0].Should().Be(0);
		values[^1].Should().Be(8);
		values.Should().Equal([0, 2, 4, 6, 8]);
	}

	[Fact]
	public void Linspace_Double_ReturnsEvenlySpacedValues()
	{
		var values = GeneratorsModule.Linspace(0d, 4d, 3);

		values.Should().HaveCount(3);
		values[0].Should().Be(0d);
		values[^1].Should().Be(4d);
		values[1].Should().Be(2d);
	}

	[Fact]
	public void Linspace_SinglePoint_ReturnsStartOnly()
	{
		var values = GeneratorsModule.Linspace(7, 99, 1);

		values.Should().Equal([7]);
	}

	[Fact]
	public void Linspace_ZeroPoints_ReturnsEmpty()
	{
		var values = GeneratorsModule.Linspace(7, 99, 0);

		values.Should().BeEmpty();
	}

	[Fact]
	public void Arange_Float_NonZeroStart_IncludesEverySampleBeforeEnd()
	{
		var values = GeneratorsModule.Arange(1f, 8f, 2f);

		values.Should().Equal([1f, 3f, 5f, 7f]);
	}

	[Fact]
	public void Arange_Float_StopNotOnStep_ExcludesStop()
	{
		var values = GeneratorsModule.Arange(0f, 5f, 2f);

		values.Should().Equal([0f, 2f, 4f]);
	}

	[Fact]
	public void Arange_Float_NegativeStepFromBelowStop_IsEmpty()
	{
		var values = GeneratorsModule.Arange(0f, 4f, -1f);

		values.Should().BeEmpty();
	}

	[Fact]
	public void Arange_Float_NegativeStepToNegativeStop_CountsDown()
	{
		var values = GeneratorsModule.Arange(0f, -4f, -1f);

		values.Should().Equal([0f, -1f, -2f, -3f]);
	}

	[Fact]
	public void Arange_Float_DescendingWithNegativeInterval_CountsDownToStop()
	{
		var values = GeneratorsModule.Arange(5f, 0f, -2f);

		values.Should().Equal([5f, 3f, 1f]);
	}

	[Fact]
	public void Arange_Float_DescendingWithPositiveInterval_FlipsInterval()
	{
		var values = GeneratorsModule.Arange(5f, 0f, 2f);

		values.Should().Equal([5f, 3f, 1f]);
	}

	[Fact]
	public void Arange_Float_StartEqualsStop_IsEmpty()
	{
		GeneratorsModule.Arange(3f, 3f, 1f).Should().BeEmpty();
	}

	[Fact]
	public void Arange_Float_SingleSample_ReturnsStartOnly()
	{
		GeneratorsModule.Arange(0f, 1f, 1f).Should().Equal([0f]);
	}

	[Fact]
	public void Arange_Float_NonFiniteRange_Throws()
	{
		Action infinite = () => GeneratorsModule.Arange(0f, float.PositiveInfinity, 1f);
		Action nan = () => GeneratorsModule.Arange(float.NaN, 1f, 1f);

		infinite.Should().Throw<ArgumentOutOfRangeException>();
		nan.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Arange_Double_NonDivisibleStep_HasNoAccumulatedDrift()
	{
		var values = GeneratorsModule.Arange(0d, 1d, 0.1d);

		values.Should().HaveCount(10);
		for (int i = 0; i < values.Length; i++)
			values[i].Should().BeApproximately(i * 0.1d, 1e-12);
	}

	[Fact]
	public void Arange_Int_ZeroInterval_Throws()
	{
		Action act = () => GeneratorsModule.Arange(0, 4, 0);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Arange_Double_ZeroInterval_Throws()
	{
		Action act = () => GeneratorsModule.Arange(0d, 4d, 0d);

		act.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Arange_Int_StopEqualsStart_IsEmpty()
	{
		GeneratorsModule.Arange(2, 2, 1).Should().BeEmpty();
	}

	[Fact]
	public void Linspace_Int_TruncatesAndKeepsExactEndpoint()
	{
		var values = GeneratorsModule.Linspace(0, 10, 4);

		values.Should().Equal([0, 3, 6, 10]);
	}

	[Fact]
	public void Linspace_Int_NegativeRange_TruncatesTowardZero()
	{
		var values = GeneratorsModule.Linspace(-5, 0, 4);

		values.Should().Equal([-5, -3, -1, 0]);
	}

	[Fact]
	public void Linspace_Int_SinglePoint_ReturnsStartOnly()
	{
		GeneratorsModule.Linspace(7, 99, 1).Should().Equal([7]);
	}

	[Fact]
	public void Linspace_Double_EndpointIsExact()
	{
		var values = GeneratorsModule.Linspace(0d, 1d, 11);

		values[^1].Should().Be(1d);
	}

	[Fact]
	public void Linspace_NegativeCount_Throws()
	{
		Action intCount = () => GeneratorsModule.Linspace(0, 1, -1);
		Action floatCount = () => GeneratorsModule.Linspace(0f, 1f, -1);

		intCount.Should().Throw<ArgumentOutOfRangeException>();
		floatCount.Should().Throw<ArgumentOutOfRangeException>();
	}

	[Fact]
	public void Linspace_Float_SinglePoint_ReturnsStartOnly()
	{
		GeneratorsModule.Linspace(2.5f, 9f, 1).Should().Equal([2.5f]);
	}

	[Fact]
	public void Linspace_Float_ZeroPoints_ReturnsEmpty()
	{
		GeneratorsModule.Linspace(0f, 1f, 0).Should().BeEmpty();
	}
}
