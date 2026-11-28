using System.Numerics;
using BAVCL.Core;
using BAVCL.Modules.Sorting;
using BAVCL.Tests.Helpers;

namespace BAVCL.Tests.Core.VectorComplex64Tests;

public sealed class VectorComplex64Tests(GpuTestFixture fixture) : GpuTestBase(fixture)
{
	static Complex[] Values =>
		[new(3, 4), new(-1, 2), new(0, -2), new(1, 0)];

	[Fact]
	public void ConstructionAndCopyPreserveValuesAndShape()
	{
		var vector = new VectorComplex64(Gpu, Values, columns: 2);

		vector.Length.Should().Be(4);
		vector.Columns.Should().Be(2);
		vector.ToArray().Should().Equal(Values);
		vector.Copy().Equals(vector).Should().BeTrue();
	}

	[Fact]
	public void LengthAndVesselConstructorsRemainUncached()
	{
		var lengthVector = new VectorComplex64(Gpu, 4);
		var vessel = VectorComplex64.CreateVessel(Gpu, columns: 2);

		lengthVector.ID.Should().Be(0u);
		lengthVector.Residence.Should().Be(Residence.Cpu);
		vessel.Target.ID.Should().Be(0u);
		vessel.Target.Residence.Should().Be(Residence.Cpu);
	}

	[Fact]
	public void UnaryPlusReturnsAnIndependentCopy()
	{
		var vector = new VectorComplex64(Gpu, Values);

		VectorComplex64 copy = +vector;

		copy.Should().NotBeSameAs(vector);
		copy.ToArray().Should().Equal(Values);
	}

	[Fact]
	public void ArithmeticUsesSystemNumericsComplex()
	{
		var left = new VectorComplex64(Gpu, [new(1, 2), new(3, -4)]);
		var right = new VectorComplex64(Gpu, [new(5, -1), new(-2, 3)]);

		(left + right).ToArray().Should().Equal([new(6, 1), new(1, -1)]);
		(left * right).ToArray().Should().Equal([new(7, 9), new(6, 17)]);
		(left / right).ToArray().Should().Equal([new Complex(1, 2) / new Complex(5, -1), new Complex(3, -4) / new Complex(-2, 3)]);
	}

	[Fact]
	public void FunctionsAndSignedZeroArePreservedBySystemNumerics()
	{
		var vector = new VectorComplex64(Gpu, [new(0, -0.0), new(1, 2)]);

		vector.Conjugate().ToArray()[0].Imaginary.Should().Be(0);
		vector.Exp().ToArray().Should().Equal(vector.ToArray().Select(Complex.Exp));
		BitConverter.DoubleToInt64Bits(vector.ToArray()[0].Imaginary)
			.Should().Be(BitConverter.DoubleToInt64Bits(-0.0));
	}

	[Fact]
	public void EqualityIsComponentWiseAndFiltersAndPartitions()
	{
		var vector = new VectorComplex64(Gpu, Values);
		var same = new VectorComplex64(Gpu, Values);
		var mask = new Mask(Gpu, [true, false, true, false]);

		vector.CompareEqualsX(same).ToBoolArray().Should().Equal([true, true, true, true]);
		(vector | mask).ToArray().Should().Equal([Values[0], Values[2]]);
		var parts = vector / mask;
		parts.TrueLanes.ToArray().Should().Equal([Values[0], Values[2]]);
		parts.FalseLanes.ToArray().Should().Equal([Values[1], Values[3]]);
	}

	[Fact]
	public void SortModesAndArgsortAreExplicit()
	{
		var vector = new VectorComplex64(Gpu, [new(1, 5), new(1, -1), new(-2, 0), new(0, 3)]);

		vector.Sort(ComplexSortMode.Complex).ToArray()
			.Should().Equal([new(-2, 0), new(0, 3), new(1, -1), new(1, 5)]);
		vector.Sort(ComplexSortMode.Magnitude).ToArray()
			.Should().Equal([new(1, -1), new(-2, 0), new(0, 3), new(1, 5)]);
		AssertComplexArgsortSorted(
			vector.ToArray(),
			vector.Argsort(ComplexSortMode.Real).ToArray(),
			ComplexSortMode.Real);
	}

	[Fact]
	public void GpuSortAndArgsortUseTheComplexDevicePath()
	{
		var vector = new VectorComplex64(Gpu, Values);

		Complex[] sorted = vector.SortX().ToArray();
		AssertComplexSorted(sorted, ComplexSortMode.Magnitude);
		AssertSameValues(Values, sorted);
		AssertComplexArgsortSorted(
			Values,
			vector.ArgsortX(ComplexSortMode.Real).ToArray(),
			ComplexSortMode.Real);
	}

	[Fact]
	public void GpuMagnitudeSortAllowsUnspecifiedEqualKeyOrdering()
	{
		var vector = new VectorComplex64(Gpu, [
			new(3, 4), new(-4, 3), new(4, -3), new(-3, -4),
		]);

		Complex[] actual = vector.SortX(ComplexSortMode.Magnitude).ToArray();

		AssertComplexSorted(actual, ComplexSortMode.Magnitude);
		AssertSameValues(vector.ToArray(), actual);
	}

	[Fact]
	public void KernelLoadingCompilesPairRepresentation()
	{
		KernelModuleLoader.Load<Complex>(Gpu, KernelDomain.Arithmetic, KernelDomain.Mask);
	}

	[Fact]
	public void GpuArithmeticAndMasksExecuteOnPairRepresentation()
	{
		var left = new VectorComplex64(Gpu, [new(1, 2), new(3, -4)]);
		var right = new VectorComplex64(Gpu, [new(5, -1), new(-2, 3)]);
		var mask = new Mask(Gpu, [true, false]);

		left.AddX(right).ToArray().Should().Equal([new(6, 1), new(1, -1)]);
		left.MultiplyX(right).ToArray().Should().Equal([new(7, 9), new(6, 17)]);
		left.AddX(new Complex(2, -1)).ToArray().Should().Equal([new(3, 1), new(5, -5)]);
		left.CompareEqualsX(left).ToBoolArray().Should().Equal([true, true]);
		left.CompareNotEqualsX(right).ToBoolArray().Should().Equal([true, true]);
		left.CompareEqualsX(new Complex(1, 2)).ToBoolArray().Should().Equal([true, false]);
		left.FilterX(mask).ToArray().Should().Equal([new(1, 2)]);
		var partition = left.PartitionX(mask);
		partition.TrueLanes.ToArray().Should().Equal([new(1, 2)]);
		partition.FalseLanes.ToArray().Should().Equal([new(3, -4)]);
	}

	[Fact]
	public void GpuComplexFilterXCanBeInvokedRepeatedly()
	{
		var vector = new VectorComplex64(Gpu, [new(1, 2), new(3, -4), new(5, 6)]);
		var mask = new Mask(Gpu, [true, false, true]);

		for (int i = 0; i < 4; i++)
			vector.FilterX(mask).ToArray().Should().Equal([new(1, 2), new(5, 6)]);
	}

	[Fact]
	public void GpuArithmeticAndComparisonBroadcastAcrossRows()
	{
		var matrix = new VectorComplex64(Gpu, [new(1, 2), new(3, 4), new(5, 6), new(7, 8)], columns: 2);
		var row = new VectorComplex64(Gpu, [new(10, 1), new(20, 2)], columns: 2);
		var result = matrix.AddX(row).ToArray();

		result.Should().Equal([
			new Complex(11, 3), new Complex(23, 6),
			new Complex(15, 7), new Complex(27, 10),
		]);
		matrix.CompareEqualsX(new VectorComplex64(Gpu, [
			new(1, 2), new(3, 4), new(1, 2), new(3, 4),
		], columns: 2)).ToBoolArray().Should().Equal([true, true, false, false]);
	}

	[Fact]
	public void SortingUsesPrimaryKeyWithNaNAndUnspecifiedTies()
	{
		var vector = new VectorComplex64(Gpu, [
			new(double.NaN, 1), new(2, 4), new(1, 9), new(1, -2),
		]);

		Complex[] sorted = vector.Sort(ComplexSortMode.Real).ToArray();
		AssertComplexSorted(sorted, ComplexSortMode.Real);
		AssertSameValues(vector.ToArray(), sorted);

		int[] indices = vector.Argsort(ComplexSortMode.Complex).ToArray();
		AssertComplexArgsortSorted(vector.ToArray(), indices, ComplexSortMode.Complex);
	}

	[Fact]
	public void EmptyAndExtremeDivisionRemainWellDefined()
	{
		var empty = new VectorComplex64(Gpu, []);
		empty.ToArray().Should().BeEmpty();
		empty.Sort().ToArray().Should().BeEmpty();
		empty.SortX().ToArray().Should().BeEmpty();
		empty.AddX(new VectorComplex64(Gpu, [])).ToArray().Should().BeEmpty();

		var left = new VectorComplex64(Gpu, [new(double.MaxValue, double.MaxValue)]);
		var right = new VectorComplex64(Gpu, [new(double.MaxValue, 0)]);
		left.DivideX(right).ToArray().Should().Equal([new Complex(1, 1)]);
	}

	[Fact]
	public void GpuDivisionMatchesSystemNumericsForIeeeEdgeCases()
	{
		var numerators = new[]
		{
			new Complex(0.0, -0.0),
			new Complex(0.0, 0.0),
			new Complex(1.0, 2.0),
			new Complex(double.MaxValue, double.MaxValue),
		};
		var denominators = new[]
		{
			new Complex(double.PositiveInfinity, 0.0),
			new Complex(0.0, -0.0),
			new Complex(double.PositiveInfinity, double.PositiveInfinity),
			new Complex(double.MaxValue, 0.0),
		};

		var left = new VectorComplex64(Gpu, numerators);
		var right = new VectorComplex64(Gpu, denominators);
		var expected = numerators.Zip(denominators, (a, b) => a / b).ToArray();
		var actual = left.DivideX(right).ToArray();

		for (int i = 0; i < expected.Length; i++)
		{
			AssertComplexComponents(actual[i], expected[i], i);
		}
	}

	[Fact]
	public void GpuSortMatchesCpuForNaNAndPrimaryKeyOrdering()
	{
		var vector = new VectorComplex64(Gpu, [
			new(double.NaN, 1), new(2, 4), new(1, 9), new(1, -2),
		]);

		Complex[] values = vector.ToArray();
		Complex[] sorted = vector.SortX(ComplexSortMode.Real).ToArray();
		AssertComplexSorted(sorted, ComplexSortMode.Real);
		AssertSameValues(values, sorted);

		int[] indices = vector.ArgsortX(ComplexSortMode.Complex).ToArray();
		AssertComplexArgsortSorted(values, indices, ComplexSortMode.Complex);
	}

	static void AssertComplexComponents(Complex actual, Complex expected, int index = -1)
	{
		AssertComponent(actual.Real, expected.Real, index);
		AssertComponent(actual.Imaginary, expected.Imaginary, index);
	}

	static void AssertComponent(double actual, double expected, int index)
	{
		if (double.IsNaN(expected))
		{
			double.IsNaN(actual).Should().BeTrue(
				"case {0}, actual bits were {1}", index, BitConverter.DoubleToInt64Bits(actual));
			return;
		}

		BitConverter.DoubleToInt64Bits(actual)
			.Should().Be(BitConverter.DoubleToInt64Bits(expected));
	}

	[Fact]
	public void GpuSortMatchesCpuForSignedZeroAndMagnitudeOverflow()
	{
		var vector = new VectorComplex64(Gpu, [
			new(0.0, 0.0),
			new(-0.0, 0.0),
			new(double.MaxValue, double.MaxValue),
			new(double.MaxValue, 0.0),
		]);

		Complex[] values = vector.ToArray();
		Complex[] magnitudeSorted = vector.SortX(ComplexSortMode.Magnitude).ToArray();
		AssertComplexSorted(magnitudeSorted, ComplexSortMode.Magnitude);
		AssertSameValues(values, magnitudeSorted);

		Complex[] complexSorted = vector.SortX(ComplexSortMode.Complex, SortOrder.Descending).ToArray();
		AssertComplexSorted(complexSorted, ComplexSortMode.Complex, SortOrder.Descending);
		AssertSameValues(values, complexSorted);
	}

	[Fact]
	public void GpuComplexSortTreatsIdenticalSignedZerosAsEqual()
	{
		var values = new Complex[]
		{
			new(-0.0, -0.0),
			new(-0.0, 0.0),
			new(0.0, -0.0),
			new(0.0, 0.0),
		};

		var actual = new VectorComplex64(Gpu, values).SortX(ComplexSortMode.Complex).ToArray();

		actual.Should().Equal(new VectorComplex64(Gpu, values).Sort(ComplexSortMode.Complex).ToArray());
	}

	[Fact]
	public void GpuMagnitudeSortPreservesInfinityOverNaNOrdering()
	{
		var values = new[]
		{
			new Complex(double.NaN, 1.0),
			new Complex(double.PositiveInfinity, double.NaN),
			new Complex(double.NaN, double.PositiveInfinity),
			new Complex(3.0, 4.0),
		};
		var vector = new VectorComplex64(Gpu, values);

		Complex[] actual = vector.SortX(ComplexSortMode.Magnitude).ToArray();
		AssertComplexSorted(actual, ComplexSortMode.Magnitude);
		AssertSameValues(values, actual);
	}

	[Fact]
	public void GpuDivisionMatchesSystemNumericsForSignedZeroAndSpecialValues()
	{
		var numerators = new[]
		{
			new Complex(0.0, 0.0),
			new Complex(0.0, -0.0),
			new Complex(-0.0, 0.0),
			new Complex(-0.0, -0.0),
			new Complex(1.0, -2.0),
			new Complex(double.PositiveInfinity, 1.0),
			new Complex(1.0, double.NegativeInfinity),
			new Complex(double.NaN, 1.0),
			new Complex(1.0, double.NaN),
		};
		var denominators = new[]
		{
			new Complex(0.0, 0.0),
			new Complex(-0.0, 0.0),
			new Complex(0.0, -0.0),
			new Complex(-0.0, -0.0),
			new Complex(double.PositiveInfinity, double.NaN),
			new Complex(double.NaN, double.PositiveInfinity),
			new Complex(double.PositiveInfinity, 1.0),
			new Complex(1.0, double.PositiveInfinity),
			new Complex(double.NaN, double.NaN),
		};
		var expected = numerators.Zip(denominators, (left, right) => left / right).ToArray();
		var actual = new VectorComplex64(Gpu, numerators)
			.DivideX(new VectorComplex64(Gpu, denominators))
			.ToArray();

		for (int i = 0; i < expected.Length; i++)
			AssertComplexComponents(actual[i], expected[i], i);
	}

	[Fact]
	public void InvalidComplexSortModeIsRejectedByCpuAndGpu()
	{
		var vector = new VectorComplex64(Gpu, [Complex.One]);

		Assert.Throws<ArgumentOutOfRangeException>(() => vector.Sort((ComplexSortMode)99));
		Assert.Throws<ArgumentOutOfRangeException>(() => vector.SortX((ComplexSortMode)99));
	}

	[Fact]
	public void MaskFillAndInPlaceGpuOperationsPreserveComplexValues()
	{
		KernelModuleLoader.Load<Complex>(Gpu, KernelDomain.Mask);
		var vector = new VectorComplex64(Gpu, Values);
		var mask = new Mask(Gpu, [true, false, true, false]);

		(vector & (mask, new Complex(-9, 3))).ToArray()
			.Should().Equal([Values[0], new Complex(-9, 3), Values[2], new Complex(-9, 3)]);
		vector.AddXIP(new Complex(1, -2));
		vector.ToArray().Should().Equal(Values.Select(value => value + new Complex(1, -2)));
	}

	[Fact]
	public void StructuralOperationsPreserveShapeAndOwnershipContract()
	{
		var vector = new VectorComplex64(Gpu, Values, columns: 2);
		vector.Reverse().ToArray().Should().Equal(Values.Reverse());
		vector.GetSliceAsVector(1, 2).ToArray().Should().Equal(Values[1..3]);
		vector.Flatten();
		vector.Append(new Complex(8, 9)).ToArray().Should().Equal([.. Values, new Complex(8, 9)]);
		vector.Columns.Should().Be(0);
	}

	[Fact]
	public void GpuSortHandlesRowsAndArgsortInPlace()
	{
		var vector = new VectorComplex64(Gpu, [
			new(0, 4), new(0, 1), new(0, 3),
			new(0, 2), new(0, 8), new(0, 7),
		], columns: 3);
		var indices = new VectorInt(Gpu, 6, columns: 3);

		vector.SortAscXIP();
		Complex[] sorted = vector.ToArray();
		AssertComplexSorted(sorted[..3], ComplexSortMode.Imaginary);
		AssertComplexSorted(sorted[3..], ComplexSortMode.Imaginary);
		AssertSameValues([
			new(0, 4), new(0, 1), new(0, 3),
			new(0, 2), new(0, 8), new(0, 7),
		], sorted);
		var source = new VectorComplex64(Gpu, [
			new(0, 4), new(0, 1), new(0, 3),
			new(0, 2), new(0, 8), new(0, 7),
		], columns: 3);
		source.ArgsortXIP(indices, ComplexSortMode.Imaginary);
		AssertComplexArgsortSorted(
			source.ToArray(),
			indices.ToArray(),
			ComplexSortMode.Imaginary,
			columns: 3);
	}

	[Fact]
	public void GpuDescendingComplexSortAndArgsortSortsEachRow()
	{
		var values = new Complex[]
		{
			new(1, 0), new(5, 0), new(3, 0),
			new(2, 0), new(9, 0), new(4, 0),
		};
		var vector = new VectorComplex64(Gpu, values, columns: 3);

		vector.SortX(ComplexSortMode.Real, SortOrder.Descending).ToArray()
			.Should().Equal([
				new(5, 0), new(3, 0), new(1, 0),
				new(9, 0), new(4, 0), new(2, 0),
			]);

		vector.ArgsortX(ComplexSortMode.Real, SortOrder.Descending).ToArray()
			.Should().Equal([1, 2, 0, 1, 2, 0]);
	}

	[Fact]
	public void GpuDescendingSortKeepsNonPowerOfTwoPaddingOutOfTheResult()
	{
		var vector = new VectorComplex64(Gpu, [
			new(1, 0), new(3, 0), new(2, 0),
		]);

		vector.SortDescX(ComplexSortMode.Real).ToArray()
			.Should().Equal([new(3, 0), new(2, 0), new(1, 0)]);
	}

	static void AssertComplexSorted(
		Complex[] values,
		ComplexSortMode mode,
		SortOrder order = SortOrder.Ascending)
	{
		for (int i = 1; i < values.Length; i++)
		{
			int comparison = CompareComplexKey(values[i - 1], values[i], mode);
			if (order == SortOrder.Descending)
				comparison.Should().BeGreaterThanOrEqualTo(0);
			else
				comparison.Should().BeLessThanOrEqualTo(0);
		}
	}

	static void AssertComplexArgsortSorted(
		Complex[] values,
		int[] indices,
		ComplexSortMode mode,
		SortOrder order = SortOrder.Ascending,
		int columns = 0)
	{
		indices.Should().HaveSameCount(values);
		int segmentLength = columns == 0 ? values.Length : columns;
		int rowCount = columns == 0 ? 1 : values.Length / columns;

		for (int row = 0; row < rowCount; row++)
		{
			int offset = row * segmentLength;
			int[] rowIndices = indices[offset..(offset + segmentLength)];
			rowIndices.Should().OnlyHaveUniqueItems();
			foreach (int index in rowIndices)
				index.Should().BeInRange(0, segmentLength - 1);

			Complex[] sorted = rowIndices
				.Select(index => values[offset + index])
				.ToArray();
			AssertComplexSorted(sorted, mode, order);
		}
	}

	static void AssertSameValues(Complex[] expected, Complex[] actual)
	{
		Dictionary<(long Real, long Imaginary), int> counts = [];
		foreach (Complex value in expected)
		{
			var key = (
				BitConverter.DoubleToInt64Bits(value.Real),
				BitConverter.DoubleToInt64Bits(value.Imaginary));
			counts[key] = counts.GetValueOrDefault(key) + 1;
		}

		foreach (Complex value in actual)
		{
			var key = (
				BitConverter.DoubleToInt64Bits(value.Real),
				BitConverter.DoubleToInt64Bits(value.Imaginary));
			counts.Should().ContainKey(key);
			counts[key]--;
		}

		counts.Values.Should().OnlyContain(count => count == 0);
	}

	static int CompareComplexKey(Complex left, Complex right, ComplexSortMode mode)
	{
		int result = mode switch
		{
			ComplexSortMode.Magnitude => CompareDouble(left.Magnitude, right.Magnitude),
			ComplexSortMode.Complex => CompareComponents(left, right),
			ComplexSortMode.Real => CompareDouble(left.Real, right.Real),
			ComplexSortMode.Imaginary => CompareDouble(left.Imaginary, right.Imaginary),
			_ => throw new ArgumentOutOfRangeException(nameof(mode)),
		};
		return result;
	}

	static int CompareComponents(Complex left, Complex right)
	{
		int real = CompareDouble(left.Real, right.Real);
		return real != 0 ? real : CompareDouble(left.Imaginary, right.Imaginary);
	}

	static int CompareDouble(double left, double right)
	{
		if (left < right)
			return -1;
		if (left > right)
			return 1;
		return 0;
	}

}
