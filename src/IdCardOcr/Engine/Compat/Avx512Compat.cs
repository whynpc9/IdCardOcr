// Predicate-based AVX-512 compare for the kernels, on every target framework.
// - net8: Avx512F.Compare(left, right, FloatComparisonMode) is declared in the reference assemblies
//   but the .NET 8 runtime throws PlatformNotSupportedException from it.
// - net9+: forwarding `mode` to Avx512F.Compare through a helper makes the predicate a non-constant
//   argument wherever the helper isn't inlined (e.g. Tier-0), and that fallback path gave wrong
//   results on AVX-512 hardware.
// So each predicate maps to its named Avx512F.Compare* method (same vcmpps/vcmppd instruction); with
// a constant `mode` at the call site the switch folds away once inlined.
// Declared in the global namespace so the upstream namespaces (Sdcb.SimdOnnx.*, Sdcb.SimdPaddleOCR.*) see it.
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.X86;

internal static class Avx512Compat
{
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public static Vector512<float> Compare(Vector512<float> left, Vector512<float> right, FloatComparisonMode mode) => mode switch
    {
        FloatComparisonMode.OrderedEqualNonSignaling => Avx512F.CompareEqual(left, right),
        FloatComparisonMode.OrderedGreaterThanNonSignaling => Avx512F.CompareGreaterThan(left, right),
        FloatComparisonMode.OrderedLessThanNonSignaling => Avx512F.CompareLessThan(left, right),
        FloatComparisonMode.OrderedLessThanOrEqualNonSignaling => Avx512F.CompareLessThanOrEqual(left, right),
        FloatComparisonMode.UnorderedNonSignaling => Avx512F.CompareUnordered(left, right),
        FloatComparisonMode.UnorderedNotLessThanNonSignaling => Avx512F.CompareNotLessThan(left, right),
        _ => throw new NotSupportedException($"FloatComparisonMode {mode} is not mapped."),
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
        _ => throw new NotSupportedException($"FloatComparisonMode {mode} is not mapped."),
    };
}
