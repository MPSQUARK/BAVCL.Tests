using BAVCL.Tests.Helpers;

namespace BAVCL.Tests.Core.VectorTests;

public class VectorFactoriesTests(GpuTestFixture fixture) : GpuTestBase(fixture)
{
    [Fact]
    public void ZerosX_CreatesZeroFilledVector()
    {
        var vector = Vector.ZerosX(5, 0, gpu: Gpu);

        SyncValues(vector).Should().AllBeEquivalentTo(0f);
        vector.Length.Should().Be(5);
    }

    [Fact]
    public void OnesX_CreatesOneFilledVector()
    {
        var vector = Vector.OnesX(4, gpu: Gpu);

        SyncValues(vector).Should().AllBeEquivalentTo(1f);
    }

    [Fact]
    public void FillX_CreatesConstantVector()
    {
        var vector = Vector.FillX(3.5f, 3, 0, gpu: Gpu);

        SyncValues(vector).Should().AllBeEquivalentTo(3.5f);
    }

    [Fact]
    public void Arange_StaticArray_ReturnsExpectedSequence()
    {
        var values = GeneratorsModule.Arange(0f, 4f, 1f);

        values.Should().HaveCount(4);
        values.ShouldBeCloseTo([0f, 1f, 2f, 3f]);
    }

    [Fact]
    public void Arange_NegativeRangeWithPositiveStep_AdjustsStep()
    {
        var values = GeneratorsModule.Arange(0f, -4f, 1f);

        values.Should().HaveCount(4);
        values.ShouldBeCloseTo([0f, -1f, -2f, -3f]);
    }

    [Fact]
    public void ArangeX_CreatesVector()
    {
        var vector = Vector.ArangeX(2f, 8f, 2f, gpu: Gpu);

        SyncValues(vector).ShouldBeCloseTo([2f, 4f, 6f]);
    }

    [Fact]
    public void ArangeX_UsesHalfOpenNonDivisibleRange()
    {
        var vector = Vector.ArangeX(0f, 10f, 3f, gpu: Gpu);

        SyncValues(vector).ShouldBeCloseTo([0f, 3f, 6f, 9f]);
    }

    [Fact]
    public void ArangeX_AdjustsPositiveStepForDescendingRange()
    {
        var vector = Vector.ArangeX(8f, 2f, 2f, gpu: Gpu);

        SyncValues(vector).ShouldBeCloseTo([8f, 6f, 4f]);
    }

    [Fact]
    public void Linspace_StaticArray_ReturnsEvenlySpacedValues()
    {
        var values = GeneratorsModule.Linspace(0f, 10f, 5);

        values.Should().HaveCount(5);
        values[0].Should().Be(0f);
        values[^1].Should().Be(10f);
    }

    [Fact]
    public void LinspaceX_CreatesVector()
    {
        var vector = Vector.LinspaceX(0f, 4f, 3, gpu: Gpu);

        SyncValues(vector).ShouldBeCloseTo([0f, 2f, 4f]);
    }

    [Fact]
    public void LinspaceX_IncludesBothEndpoints()
    {
        var vector = Vector.LinspaceX(-1f, 1f, 5, gpu: Gpu);

        SyncValues(vector).ShouldBeCloseTo([-1f, -0.5f, 0f, 0.5f, 1f]);
    }
}
