// Avx512F.Compare(left, right, FloatComparisonMode) is declared in the .NET 8 reference assemblies,
// but the .NET 8 runtime throws PlatformNotSupportedException from it. A static extension can't
// shadow a real member, so the AVX-512 kernels call this helper instead: on net9+ it is the real
// API; on net8 it maps each predicate the kernels use to the named Avx512F.Compare* method.
// Declared in the global namespace so the upstream namespaces (Sdcb.SimdOnnx.*, Sdcb.SimdPaddleOCR.*) see it.
using System.Diagnostics.CodeAnalysis;
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

internal static class Avx512Compat
{
#if NET9_0_OR_GREATER
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector512<float> Compare(Vector512<float> left, Vector512<float> right, [ConstantExpected(Max = FloatComparisonMode.UnorderedTrueSignaling)] FloatComparisonMode mode) =>
        Avx512F.Compare(left, right, mode);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector512<double> Compare(Vector512<double> left, Vector512<double> right, [ConstantExpected(Max = FloatComparisonMode.UnorderedTrueSignaling)] FloatComparisonMode mode) =>
        Avx512F.Compare(left, right, mode);
#else
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector512<float> Compare(Vector512<float> left, Vector512<float> right, FloatComparisonMode mode) => mode switch
    {
        FloatComparisonMode.OrderedEqualNonSignaling => Avx512F.CompareEqual(left, right),
        FloatComparisonMode.OrderedGreaterThanNonSignaling => Avx512F.CompareGreaterThan(left, right),
        FloatComparisonMode.OrderedLessThanNonSignaling => Avx512F.CompareLessThan(left, right),
        FloatComparisonMode.OrderedLessThanOrEqualNonSignaling => Avx512F.CompareLessThanOrEqual(left, right),
        FloatComparisonMode.UnorderedNonSignaling => Avx512F.CompareUnordered(left, right),
        FloatComparisonMode.UnorderedNotLessThanNonSignaling => Avx512F.CompareNotLessThan(left, right),
        _ => throw new NotSupportedException($"FloatComparisonMode {mode} has no .NET 8 mapping."),
    };

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector512<double> Compare(Vector512<double> left, Vector512<double> right, FloatComparisonMode mode) => mode switch
    {
        FloatComparisonMode.OrderedEqualNonSignaling => Avx512F.CompareEqual(left, right),
        FloatComparisonMode.OrderedGreaterThanNonSignaling => Avx512F.CompareGreaterThan(left, right),
        FloatComparisonMode.OrderedLessThanNonSignaling => Avx512F.CompareLessThan(left, right),
        FloatComparisonMode.OrderedLessThanOrEqualNonSignaling => Avx512F.CompareLessThanOrEqual(left, right),
        FloatComparisonMode.UnorderedNonSignaling => Avx512F.CompareUnordered(left, right),
        FloatComparisonMode.UnorderedNotLessThanNonSignaling => Avx512F.CompareNotLessThan(left, right),
        _ => throw new NotSupportedException($"FloatComparisonMode {mode} has no .NET 8 mapping."),
    };
#endif
}
