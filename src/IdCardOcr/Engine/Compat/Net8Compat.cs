#if !NET9_0_OR_GREATER
// .NET 8 shims for SIMD APIs added in .NET 9. They are C# 14 static extension members, so the
// call sites (Vector256.FusedMultiplyAdd, Avx512F.Compare, Avx512F.MoveMask) compile unchanged on
// both targets; on net9+ the real APIs are used and this file is compiled out.
// Declared in the global namespace so the upstream namespaces (Sdcb.SimdOnnx.*, Sdcb.SimdPaddleOCR.*) see it.
using System.Runtime.CompilerServices;
using System.Runtime.Intrinsics;
using System.Runtime.Intrinsics.Arm;
using System.Runtime.Intrinsics.X86;

internal static class Net8Compat
{
    extension(Vector128)
    {
        /// <summary>Fused (single-rounding) a * b + c, matching the .NET 9 API on every platform.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector128<float> FusedMultiplyAdd(Vector128<float> a, Vector128<float> b, Vector128<float> c)
        {
            if (Fma.IsSupported) return Fma.MultiplyAdd(a, b, c);
            if (AdvSimd.IsSupported) return AdvSimd.FusedMultiplyAdd(c, a, b);
            return Vector128.Create(
                MathF.FusedMultiplyAdd(a.GetElement(0), b.GetElement(0), c.GetElement(0)),
                MathF.FusedMultiplyAdd(a.GetElement(1), b.GetElement(1), c.GetElement(1)),
                MathF.FusedMultiplyAdd(a.GetElement(2), b.GetElement(2), c.GetElement(2)),
                MathF.FusedMultiplyAdd(a.GetElement(3), b.GetElement(3), c.GetElement(3)));
        }
    }

    extension(Vector256)
    {
        /// <summary>Fused (single-rounding) a * b + c, matching the .NET 9 API on every platform.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector256<float> FusedMultiplyAdd(Vector256<float> a, Vector256<float> b, Vector256<float> c)
        {
            if (Fma.IsSupported) return Fma.MultiplyAdd(a, b, c);
            return Vector256.Create(
                Vector128.FusedMultiplyAdd(a.GetLower(), b.GetLower(), c.GetLower()),
                Vector128.FusedMultiplyAdd(a.GetUpper(), b.GetUpper(), c.GetUpper()));
        }
    }

    extension(Avx512F)
    {
        /// <summary>vcmpps with an explicit predicate; .NET 8 only exposes the named Compare* forms.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector512<float> Compare(Vector512<float> left, Vector512<float> right, FloatComparisonMode mode) => mode switch
        {
            FloatComparisonMode.OrderedEqualNonSignaling => Avx512F.CompareEqual(left, right),
            FloatComparisonMode.OrderedGreaterThanNonSignaling => Avx512F.CompareGreaterThan(left, right),
            FloatComparisonMode.OrderedLessThanNonSignaling => Avx512F.CompareLessThan(left, right),
            FloatComparisonMode.OrderedLessThanOrEqualNonSignaling => Avx512F.CompareLessThanOrEqual(left, right),
            FloatComparisonMode.UnorderedNonSignaling => Avx512F.CompareUnordered(left, right),
            FloatComparisonMode.UnorderedNotLessThanNonSignaling => Avx512F.CompareNotLessThan(left, right),
            _ => throw new NotSupportedException($"FloatComparisonMode {mode} has no .NET 8 shim."),
        };

        /// <summary>vcmppd with an explicit predicate; .NET 8 only exposes the named Compare* forms.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Vector512<double> Compare(Vector512<double> left, Vector512<double> right, FloatComparisonMode mode) => mode switch
        {
            FloatComparisonMode.OrderedEqualNonSignaling => Avx512F.CompareEqual(left, right),
            FloatComparisonMode.OrderedGreaterThanNonSignaling => Avx512F.CompareGreaterThan(left, right),
            FloatComparisonMode.OrderedLessThanNonSignaling => Avx512F.CompareLessThan(left, right),
            FloatComparisonMode.OrderedLessThanOrEqualNonSignaling => Avx512F.CompareLessThanOrEqual(left, right),
            FloatComparisonMode.UnorderedNonSignaling => Avx512F.CompareUnordered(left, right),
            FloatComparisonMode.UnorderedNotLessThanNonSignaling => Avx512F.CompareNotLessThan(left, right),
            _ => throw new NotSupportedException($"FloatComparisonMode {mode} has no .NET 8 shim."),
        };

        /// <summary>Sign-bit mask of the 16 lanes.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int MoveMask(Vector512<float> value) => (int)value.ExtractMostSignificantBits();

        /// <summary>Sign-bit mask of the 8 lanes.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int MoveMask(Vector512<double> value) => (int)value.ExtractMostSignificantBits();
    }
}

// Separate container: same-signature static extensions compile to clashing methods in one class.
internal static class Net8CompatAvx512DQ
{
    extension(Avx512DQ)
    {
        /// <summary>Sign-bit mask of the 8 lanes.</summary>
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int MoveMask(Vector512<double> value) => (int)value.ExtractMostSignificantBits();
    }
}
#endif
