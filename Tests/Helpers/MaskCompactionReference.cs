using BAVCL.Modules.Masking;

namespace BAVCL.Tests.Helpers;

internal static class MaskCompactionReference
{
	internal static Vector Filter(Vector vector, Mask mask, bool syncToGpu = true) =>
		new(vector.Gpu, Select(vector.ToArray(), mask.ToBoolArray()), cache: syncToGpu);

	internal static Vector FilterX(Vector vector, Mask mask) => Filter(vector, mask);

	internal static VectorInt FilterX(VectorInt vector, Mask mask) =>
		new(vector.Gpu, Select(vector.ToArray(), mask.ToBoolArray()));

	internal static (Vector TrueLanes, Vector FalseLanes) PartitionX(Vector vector, Mask mask)
	{
		bool[] bits = mask.ToBoolArray();
		float[] values = vector.ToArray();
		return (
			new Vector(vector.Gpu, Select(values, bits, true)),
			new Vector(vector.Gpu, Select(values, bits, false)));
	}

	internal static VectorInt Where(Mask mask)
	{
		bool[] bits = mask.ToBoolArray();
		return new VectorInt(mask.Gpu, Enumerable.Range(0, bits.Length).Where(index => bits[index]).ToArray());
	}

	static T[] Select<T>(T[] values, bool[] bits, bool expected = true)
	{
		var selected = new List<T>();
		for (int i = 0; i < values.Length; i++)
			if (bits[i] == expected)
				selected.Add(values[i]);
		return selected.ToArray();
	}
}
