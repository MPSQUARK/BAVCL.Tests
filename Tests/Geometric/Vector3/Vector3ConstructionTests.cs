using BAVCL.Geometric;
using BAVCL.Tests.Helpers;

namespace BAVCL.Tests.Geometric.Vector3Tests;

public class Vector3ConstructionTests(GpuTestFixture fixture) : GpuTestBase(fixture)
{
    [Fact]
    public void Constructor_WithValues_SetsLengthAndColumns()
    {
        var vec3 = new Vector3(VectorFactory.Vector3Data, gpu: Gpu);

        vec3.Length.Should().Be(9);
        vec3.Columns.Should().Be(3);
    }

    [Fact]
    public void Constructor_InvalidLength_Throws()
    {
        var act = () => new Vector3([1f, 2f], gpu: Gpu);

        act.Should().Throw<Exception>().WithMessage("*multiple of 3*");
    }

    [Fact]
    public void ZerosX_CreatesZeroFilledVector3()
    {
        var vec3 = Vector3.ZerosX(6, gpu: Gpu);

        vec3.Length.Should().Be(6);
        vec3.Residence.Should().Be(Residence.Gpu);
        vec3.SyncCPU();
        vec3.Value.Should().AllBeEquivalentTo(0f);
    }

    [Fact]
    public void FillX_CreatesConstantVector3()
    {
        var vec3 = Vector3.FillX(2.5f, 6, gpu: Gpu);

        vec3.Residence.Should().Be(Residence.Gpu);
        vec3.SyncCPU();
        vec3.Value.Should().AllBeEquivalentTo(2.5f);
    }
}
