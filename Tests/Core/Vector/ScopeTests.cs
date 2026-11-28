using BAVCL.Tests.Helpers;

namespace BAVCL.Tests.Core.VectorTests;

public class ScopeTests(GpuTestFixture fixture) : GpuTestBase(fixture)
{
	[Fact]
	public void CpuScope_Begin_nestedScopes_keepActiveCpuUntilOutermostDispose()
	{
		var vector = CreateVector([1f, 2f, 3f]);
		vector.Residence = Residence.Gpu;

		using (vector.CpuScope(Upload.Defer))
		{
			vector.Residence.Should().Be(Residence.ActiveCpu);

			using (vector.CpuScope(Upload.Defer))
			{
				vector.Residence.Should().Be(Residence.ActiveCpu);
			}

			vector.Residence.Should().Be(Residence.ActiveCpu);
		}

		vector.Residence.Should().Be(Residence.Cpu);
	}

	[Fact]
	public void CpuScope_uploadNow_uploadsOnDispose()
	{
		var vector = CreateVector([1f, 2f, 3f]);
		vector.Residence = Residence.Gpu;

		using (var scope = vector.CpuScope(Upload.Now))
		{
			scope.HasView.Should().BeTrue();
			EditableView<float> view = scope.View;
			view[0] = 99f;
		}

		vector.Residence.Should().Be(Residence.InSync);
		vector.Value.ShouldBeCloseTo([99f, 2f, 3f]);
		vector.Pull().ShouldBeCloseTo([99f, 2f, 3f]);
	}

	[Fact]
	public void CpuScope_uploadDefer_keepsResidenceCpuOnDispose()
	{
		var vector = CreateVector([1f, 2f, 3f]);
		vector.Residence = Residence.Gpu;

		using (var scope = vector.CpuScope(Upload.Defer))
		{
			EditableView<float> view = scope.View;
			view[0] = 99f;
		}

		vector.Residence.Should().Be(Residence.Cpu);
		vector.Value.ShouldBeCloseTo([99f, 2f, 3f]);
	}

	[Fact]
	public void CpuScope_Begin_crossContext_throwsWhenGpuScopeActive()
	{
		var vector = CreateVector([1f, 2f, 3f]);

		using (GpuScope.Begin(vector))
		{
			Action act = () =>
			{
				using CpuScope<float> _ = vector.CpuScope();
			};

			act.Should().Throw<InvalidOperationException>();
		}
	}

	[Fact]
	public void CpuScope_Begin_worksOnCoherenceOnlyCacheable()
	{
		var host = new CoherenceOnlyCacheable();

		using (var scope = host.CpuScope(Upload.Now))
		{
			scope.HasView.Should().BeFalse();
			host.Residence.Should().Be(Residence.ActiveCpu);
			host.SyncCpuEntered.Should().BeTrue();
		}

		host.Residence.Should().Be(Residence.InSync);
		host.UpdateCacheCalled.Should().BeTrue();
	}

	[Fact]
	public void CpuScope_View_throwsWhenNoEditableSpan()
	{
		ICacheable<float> cacheable = new CoherenceOnlyCacheable();

		using (var scope = cacheable.CpuScope())
			scope.HasView.Should().BeFalse();

		Assert.Throws<InvalidOperationException>(() =>
		{
			using var scope = cacheable.CpuScope();
			_ = scope.View;
		});
	}

	[Fact]
	public void EditCpu_outsideCpuScope_throws()
	{
		var vector = CreateVector([1f, 2f, 3f]);
		ICacheable<float> cacheable = vector;

		Action act = () => cacheable.EditCpu(_ => { });

		act.Should().Throw<InvalidOperationException>();
	}

	[Fact]
	public void GpuScope_Begin_setsActiveGpuOnModified()
	{
		var vector = CreateVector([1f, 2f, 3f]);
		vector.Residence = Residence.InSync;

		using (GpuScope.Begin(vector))
		{
			vector.Residence.Should().Be(Residence.ActiveGpu);
			vector.LiveCount.Should().Be(1u);
		}

		vector.Residence.Should().Be(Residence.Gpu);
		vector.LiveCount.Should().Be(0u);
	}

	sealed class CoherenceOnlyCacheable : ICacheable<float>
	{
		int _depth;
		ResidenceField _residence;

		public bool SyncCpuEntered { get; private set; }
		public bool UpdateCacheCalled { get; private set; }

		public Residence Residence
		{
			get => _residence.Value;
			set => _residence.Value = value;
		}

		public uint LiveCount { get; private set; }
		public uint ID { get; set; }
		public long MemorySize => 0;

		public void DeCache() { }
		void ICacheable.IncrementLiveCount() => LiveCount++;
		void ICacheable.DecrementLiveCount() => LiveCount--;
		public void SyncCPU() => SyncCpuEntered = true;
		public void SyncCPU(ILGPU.Runtime.MemoryBuffer buffer) { }
		public ILGPU.Runtime.MemoryBuffer UpdateCache()
		{
			UpdateCacheCalled = true;
			Residence = Residence.InSync;
			return null!;
		}

		public ReadOnlySpan<float> RetrieveReadOnlySpan() => [];
		void ICacheable<float>.EditCpu(Action<Memory<float>> edit)
		{
			if (_depth == 0 || !ResidenceHelper.IsActiveCpu(Residence))
				throw new InvalidOperationException($"{nameof(ICacheable<float>.EditCpu)} requires an open CpuScope.");

			edit(Memory<float>.Empty);
		}
		public ILGPU.Runtime.MemoryBuffer UpdateCache(float[] array) => UpdateCache();

		public void EnterCpuScope()
		{
			ResidenceHelper.GuardCrossContext(Residence, enteringCpu: true);
			if (Interlocked.Increment(ref _depth) != 1)
				return;

			Residence current = Residence;
			if (!ResidenceHelper.IsActiveCpu(current))
				ResidenceScopeHelper.TransitionOrReconcile(this, current, Residence.ActiveCpu);
			SyncCPU();
		}

		public void ExitCpuScope(Upload upload)
		{
			if (Interlocked.Decrement(ref _depth) != 0)
				return;

			ResidenceScopeHelper.TransitionOrReconcile(this, Residence.ActiveCpu, Residence.Cpu);
			if (upload == Upload.Now)
				UpdateCache();
		}

		public void RollbackCpuScopeEnter() => ExitCpuScope(Upload.Defer);

		public void SetResidence(Residence value) => _residence.Value = value;

		public bool TrySetResidence(Residence expected, Residence value) =>
			_residence.TryTransition(expected, value);
	}
}
