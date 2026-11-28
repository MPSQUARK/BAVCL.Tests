using BAVCL.Types;

namespace BAVCL.Tests.Core.Masking;

internal static class MaskCompactionReference
{
	public static Vector FilterX(Vector vector, Mask mask) => Filter(vector, mask, upload: Upload.Now);

	public static VectorInt FilterX(VectorInt vector, Mask mask) =>
		new(Select(vector.ToArray(), mask.ToBoolArray(), selected: true), columns: 0, upload: Upload.Now, gpu: vector.Gpu);

	public static (Vector TrueLanes, Vector FalseLanes) PartitionX(Vector vector, Mask mask) =>
		Partition(vector, mask, upload: Upload.Now);

	public static VectorInt Where(Mask mask)
	{
		bool[] bits = mask.ToBoolArray();
		int[] indices = Enumerable.Range(0, bits.Length).Where(i => bits[i]).ToArray();
		return new VectorInt(indices, columns: 0, upload: Upload.Now, gpu: mask.Gpu);
	}

	public static Vector Filter(Vector vector, Mask mask, Upload upload) =>
		new(
			Select(vector.ToArray(), mask.ToBoolArray(), selected: true),
			columns: 0,
			upload: upload,
			gpu: vector.Gpu);

	public static (Vector TrueLanes, Vector FalseLanes) Partition(
		Vector vector, Mask mask, Upload upload)
	{
		float[] values = vector.ToArray();
		bool[] bits = mask.ToBoolArray();
		return (
			new Vector(Select(values, bits, selected: true), columns: 0, upload: upload, gpu: vector.Gpu),
			new Vector(Select(values, bits, selected: false), columns: 0, upload: upload, gpu: vector.Gpu));
	}

	static T[] Select<T>(T[] values, bool[] bits, bool selected)
	{
		List<T> result = new();
		for (int i = 0; i < values.Length; i++)
			if (bits[i % bits.Length] == selected)
				result.Add(values[i]);
		return [.. result];
	}
}
