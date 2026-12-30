using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using PCRCaculator.Guild;
using UnityEngine;
using Random = System.Random;
using Elements;
using UnityEngine.Assertions;

namespace Elements
{
#if DONT_USE_EX
    [StructLayout(LayoutKind.Explicit)]
    public struct DoubleWithEx : IComparable<DoubleWithEx>, IEquatable<DoubleWithEx>
    {
        [FieldOffset(0)]
        private readonly double value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DoubleWithEx(double value = 0.0)
        {
            this.value = value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double Emulate(int hash) => value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void SetState(int seed)
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx Binomial(double p, bool val, string rnd, int order)
        {
            return val ? 1.0 : 0.0;
        }


        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DoubleWithEx Select(Func<double, double> selector, string select)
        {
            return selector(this);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator double(DoubleWithEx self) => self.value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static implicit operator DoubleWithEx(double x)
        {
            return new DoubleWithEx(x);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static explicit operator LongWithEx(DoubleWithEx x)
        {
            return (long)x.value;
        }

        // public LongWithEx ToLongWithEx() => (LongWithEx)this;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool Approximately(double _a, double _b)
        {
            return Math.Abs(_b - _a) < Math.Max(1E-14 * Math.Max(Math.Abs(_a), Math.Abs(_b)), 2.220446049250313E-16);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public LongWithEx ToLongWithEx() => BattleUtil.DoubleToLong(value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DoubleWithEx Max(double f)
        {
            return Math.Max(value, f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DoubleWithEx Min(double f)
        {
            return Math.Min(value, f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public override string ToString() => ((double)this).ToString("0.##");

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DoubleWithEx Floor() => Math.Floor(value);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DoubleWithEx Ceil() => Math.Ceiling(value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public DoubleWithEx Abs() => Math.Abs(value);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CompareTo(DoubleWithEx other) => ((double)this).CompareTo(other);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator +(DoubleWithEx a, DoubleWithEx b) => a.value + b.value;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator -(DoubleWithEx a, DoubleWithEx b) => a.value - b.value;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator *(DoubleWithEx a, DoubleWithEx b) => a.value * b.value;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator /(DoubleWithEx a, DoubleWithEx b) => a.value / b.value;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator +(DoubleWithEx a, double b) => a + (DoubleWithEx)b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator +(double a, DoubleWithEx b) => (DoubleWithEx)a + b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator +(DoubleWithEx a, float b) => a + (DoubleWithEx)b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator +(float a, DoubleWithEx b) => (DoubleWithEx)a + b;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator -(DoubleWithEx a, double b) => a - (DoubleWithEx)b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator -(double a, DoubleWithEx b) => (DoubleWithEx)a - b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator -(DoubleWithEx a, float b) => a - (DoubleWithEx)b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator -(float a, DoubleWithEx b) => (DoubleWithEx)a - b;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator *(DoubleWithEx a, double b) => a * (DoubleWithEx)b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator *(double a, DoubleWithEx b) => (DoubleWithEx)a * b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator *(DoubleWithEx a, float b) => a * (DoubleWithEx)b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator *(float a, DoubleWithEx b) => (DoubleWithEx)a * b;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator /(DoubleWithEx a, double b) => a / (DoubleWithEx)b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator /(double a, DoubleWithEx b) => (DoubleWithEx)a / b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator /(DoubleWithEx a, float b) => a / (DoubleWithEx)b;
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static DoubleWithEx operator /(float a, DoubleWithEx b) => (DoubleWithEx)a / b;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator ==(DoubleWithEx a, DoubleWithEx b) => a.Equals(b);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool operator !=(DoubleWithEx a, DoubleWithEx b) => !a.Equals(b);
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Equals(DoubleWithEx other)
        {
            return value.Equals(other.value);
        }

        public override bool Equals(object obj)
        {
            return obj is DoubleWithEx other && Equals(other);
        }

        public override int GetHashCode()
        {
            return value.GetHashCode();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string ToExpression(int hash)
        {
            return string.Empty;
        }
    }
#else
    public class DoubleWithEx : IComparable<DoubleWithEx>, IEquatable<DoubleWithEx>, IWithEx
    {
        private bool pure => min == max;
        internal bool IsConstant => pure;

        public double ToDouble() => value;
        public long ToLong() => (long)value;
        public int CompareTo(object obj) => obj is IWithEx other ? value.CompareTo(other.ToDouble()) : 1;
        private readonly double value, avg, min, max;
        private readonly Func<int, double> root;
        private int hash;
        private double cache;
        public string select, op;
        private string rnd;
        public DoubleWithEx op1, op2;
        private DoubleWithEx condition;
        internal LongWithEx IntegerSource;

        public DoubleWithEx(double value = 0.0, double avg = 0.0, double min = 0.0, double max = 0.0,
            Func<int, double> root = null)
        {
            this.value = value;
            this.avg = avg;
            this.min = min;
            this.max = max;
            this.root = root;
        }

        public double Emulate(int hash)
        {
            if (root == null) return value;
            if (hash != this.hash)
            {
                cache = root(hash);
                this.hash = hash;
            }
            return cache;
        }

        public static Random rndd = new Random();
        public static UnityRandom rand = new UnityRandom();
        public static List<int> cachedSeed = new List<int>();
        public static void SetState(int seed)
        {
            rand.InitState(seed);
            cachedSeed.Clear();
        }

        public static int GetRandN(int n)
        {
            while (cachedSeed.Count <= n) cachedSeed.Add(rand.Range(0, 1000));
            return cachedSeed[n];
        }
        internal DoubleWithEx Above(double threshold) =>
            Select(x => x > threshold ? 1d : 0d, $"above:{threshold:R}");

        internal DoubleWithEx HitsLimit(DoubleWithEx remaining) =>
            Op(this, remaining, (damage, limit) => limit == 0d || limit > 0d && limit < damage ? 1d : 0d, "hitsLimit");

        internal DoubleWithEx MinWith(DoubleWithEx limit) =>
            limit.IsConstant ? Min(limit.value) : Op(this, limit, Math.Min, "minOf");

        internal DoubleWithEx SelectCritical(DoubleWithEx critical, DoubleWithEx normal)
        {
            if (pure) return value != 0d ? critical : normal;
            return new DoubleWithEx(value != 0d ? critical.value : normal.value,
                avg * critical.avg + (1d - avg) * normal.avg,
                Math.Min(critical.min, normal.min), Math.Max(critical.max, normal.max),
                hash => Emulate(hash) != 0d ? critical.Emulate(hash) : normal.Emulate(hash))
            {
                // The exported expression format only has arithmetic operators.
                op = "selectDouble", condition = this, op1 = critical, op2 = normal
            };
        }

        internal static DoubleWithEx BinomialThousandths(int passingRolls, bool val, int order)
        {
            if (passingRolls == 0) return 0.0;
            if (passingRolls == 1000) return 1.0;
            return new DoubleWithEx(val ? 1 : 0, passingRolls / 1000.0,
                root: _ => GetRandN(order) < passingRolls ? 1 : 0, min: 0, max: 1)
            {
                rnd = $"rnd:{order}:{passingRolls - 1}"
            };
        }

        public static DoubleWithEx Binomial(double p, bool val, string rnd, int order)
        {
            p = Math.Clamp(p, 0.0, 1.0);
            if (p == 0.0) return 0.0;
            if (p == 1.0) return 1.0;
            var p0 = (long) (p * 1000);
            var result = new DoubleWithEx(val ? 1 : 0, p, root: _ => GetRandN(order) < p0 ? 1 : 0, min: 0,
                max: 1)
            {
                rnd = rnd
            };
            return result;
        }


        public DoubleWithEx Select(Func<double, double> selector, string select)
        {
            if (pure) return selector(value);
            double a = selector(min), b = selector(max);
            // Replacing zero by one is not monotonic: [0, 1] can still contain fractional divisors.
            if (select == "NonzeroTotal" && min <= 0d && max >= 0d)
            {
                a = min;
                b = Math.Max(1d, max);
            }
            return new DoubleWithEx(selector(value), selector(avg), root: hash => selector(Emulate(hash)),
                min: Math.Min(a, b), max: Math.Max(a, b))
            {
                select = select, op1 = this
            };
        }

        private static DoubleWithEx Default = new DoubleWithEx(0.0);

        internal static DoubleWithEx Op(DoubleWithEx a, DoubleWithEx b,
            Func<double, double, double> op, string ops)
        {
            a ??= Default;
            b ??= Default;
            var vala = a.value;
            var valb = b.value;
            var xs = new[]
            {
                op(a.max, b.max),
                op(a.min, b.min),
                op(a.max, b.min),
                op(a.min, b.max)
            };
            if (a.pure)
            {
                if (b.pure)
                    return op(a.value, b.value);
                return new DoubleWithEx(op(vala, b.value), op(vala, b.avg),
                    root: hash => op(vala, b.Emulate(hash)), min: xs.Min(), max: xs.Max())
                {
                    op = ops, op1 = vala, op2 = b
                };
            }

            if (b.pure)
                return new DoubleWithEx(op(a.value, valb), op(a.avg, valb),
                    root: hash => op(a.Emulate(hash), valb), min: xs.Min(), max: xs.Max())
                {
                    op = ops,
                    op1 = a,
                    op2 = valb
                };
            return new DoubleWithEx(op(a.value, b.value), op(a.avg, b.avg),
                root: hash => op(a.Emulate(hash), b.Emulate(hash)), min: xs.Min(), max: xs.Max())
            {
                op = ops,
                op1 = a,
                op2 = b
            };
        }

        public double Expect => avg;
        public double Expected(int N)
        {
            double s = 0;
            for (int i = 0; i < N; ++i)
            {
                SetState(rndd.Next());
                s += Emulate(rndd.Next());
            }
            return s / N;
        }
        public double Stddev
        {
            get
            {
                var N = GuildManager.StaticsettingData.n1;
                double s = 0, s2 = 0;
                for (int i = 0; i < N; ++i)
                {
                    SetState(rndd.Next());
                    double x = Emulate(rndd.Next());
                    s += x;
                    s2 += x * x;
                }
                return Math.Sqrt(Math.Max(0, (s2 - s * s / N) / N));
            }
        }
        public double Probability(Func<double, bool> predict)
        {
            var N = GuildManager.StaticsettingData.n2;
            int s = 0;
            for (int i = 0; i < N; ++i)
            {
                SetState(rndd.Next());
                if (predict(Emulate(rndd.Next()))) ++s;
            }
            return s / N;
        }

        public static implicit operator double(DoubleWithEx self) => self.value;

        public static implicit operator DoubleWithEx(double x) =>
            new DoubleWithEx(x, x, x, x, null);

        public static explicit operator LongWithEx(DoubleWithEx x) {
            // 判断是否接近整数
#if UNITY_5_3_OR_NEWER
            Assert.IsTrue(Math.Abs(x.value - Math.Round(x.value)) < 1e-8);
            Assert.IsTrue(Math.Abs(x.avg - Math.Round(x.avg)) < 1e-8);
            Assert.IsTrue(Math.Abs(x.min - Math.Round(x.min)) < 1e-8);
            Assert.IsTrue(Math.Abs(x.max - Math.Round(x.max)) < 1e-8);
#endif
            return new LongWithEx((long)x.value, (long)x.avg, (long)x.min, (long)x.max,
                x.root == null ? null : (hash => (long)x.root(hash)))
            {
                select = x.select ?? null,
                op = x.op ?? null,
                op1 = x.op1 ?? null,
                op2 = x.op2 ?? null
            };
        }

        // public LongWithEx ToLongWithEx() => (LongWithEx)this;

		public static bool Approximately(double _a, double _b)
		{
			return Math.Abs(_b - _a) < Math.Max(1E-14 * Math.Max(Math.Abs(_a), Math.Abs(_b)), 2.220446049250313E-16);
		}

        public LongWithEx ToLongWithEx() => SelectLong(BattleUtil.DoubleToLong, "TruncateLong");

        internal LongWithEx SelectLong(Func<double, long> convert, string operation)
        {
            if (pure) return convert(value);
            long a = convert(min), b = convert(max);
            return new LongWithEx(convert(value), convert(avg), Math.Min(a, b), Math.Max(a, b),
                hash => convert(Emulate(hash))) { select = operation, op1 = this };
        }

        public DoubleWithEx Max(double f)
        {
            if (min > f) return this;
            return Select(x => Math.Max(x, f), $"max:{f}");
        }

        public DoubleWithEx Min(double f)
        {
            if (max < f) return this;
            return Select(x => Math.Min(x, f), $"min:{f}");
        }

        public override string ToString() => pure ? ((double)this).ToString("0.##") : $"{(int)(double)this:0.##}[{(int)Expect}]";
        public DoubleWithEx Floor() => Select(Math.Floor, "floor");
        public DoubleWithEx Ceil() => Select(Math.Ceiling, "ceil");
        public DoubleWithEx Abs() => Select(Math.Abs, "abs");
        public int CompareTo(DoubleWithEx other) => ((double)this).CompareTo(other);
        public static DoubleWithEx operator +(DoubleWithEx a, DoubleWithEx b) => Op(a, b, (x, y) => x + y, "add");
        public static DoubleWithEx operator -(DoubleWithEx a, DoubleWithEx b) => Op(a, b, (x, y) => x - y, "sub");
        public static DoubleWithEx operator *(DoubleWithEx a, DoubleWithEx b)
        {
            if (b.StrictlyEquals(1.0)) return a;
            if (a.StrictlyEquals(1.0)) return b;
            return Op(a, b, (x, y) => x * y, "mul");
        }

        public static DoubleWithEx operator /(DoubleWithEx a, DoubleWithEx b) => Op(a, b, (x, y) => x / y, "div");

        public static DoubleWithEx operator +(DoubleWithEx a, double b) => a + (DoubleWithEx)b;
        public static DoubleWithEx operator +(double a, DoubleWithEx b) => (DoubleWithEx)a + b;
        public static DoubleWithEx operator +(DoubleWithEx a, float b) => a + (DoubleWithEx)b;
        public static DoubleWithEx operator +(float a, DoubleWithEx b) => (DoubleWithEx)a + b;

        public static DoubleWithEx operator -(DoubleWithEx a, double b) => a - (DoubleWithEx)b;
        public static DoubleWithEx operator -(double a, DoubleWithEx b) => (DoubleWithEx)a - b;
        public static DoubleWithEx operator -(DoubleWithEx a, float b) => a - (DoubleWithEx)b;
        public static DoubleWithEx operator -(float a, DoubleWithEx b) => (DoubleWithEx)a - b;

        public static DoubleWithEx operator *(DoubleWithEx a, double b) => a * (DoubleWithEx)b;
        public static DoubleWithEx operator *(double a, DoubleWithEx b) => (DoubleWithEx)a * b;
        public static DoubleWithEx operator *(DoubleWithEx a, float b) => a * (DoubleWithEx)b;
        public static DoubleWithEx operator *(float a, DoubleWithEx b) => (DoubleWithEx)a * b;

        public static DoubleWithEx operator /(DoubleWithEx a, double b) => a / (DoubleWithEx)b;
        public static DoubleWithEx operator /(double a, DoubleWithEx b) => (DoubleWithEx)a / b;
        public static DoubleWithEx operator /(DoubleWithEx a, float b) => a / (DoubleWithEx)b;
        public static DoubleWithEx operator /(float a, DoubleWithEx b) => (DoubleWithEx)a / b;

        public static bool operator ==(DoubleWithEx a, DoubleWithEx b) => a.Equals(b);
        public static bool operator !=(DoubleWithEx a, DoubleWithEx b) => !a.Equals(b);
        public bool Equals(DoubleWithEx other)
        {
            return value.Equals(other.value);
        }
        public bool Equals(IWithEx other)
        {
            return value.Equals(other.ToDouble());
        }

        public override bool Equals(object obj)
        {
            return obj is DoubleWithEx other && Equals(other);
        }

        public bool StrictlyEquals(double x)
        {
            return pure && value == x;
        }

        public override int GetHashCode()
        {
            return value.GetHashCode();
        }

        public DoubleWithEx ZeroCapForHp()
        {
            return new DoubleWithEx(value >= 0.0 ? value : 0.0, avg, min, max, root)
            {
                op = op, op1 = op1, op2 = op2, condition = condition, rnd = rnd, select = select, id = id
            };
        }
        
        public int id;

        public string ToExpression(int hash)
        {
            if (ExcelHelper.ExcelHelper.AsmExportEnabled)
            {
                var sb = new StringBuilder();
                ToExpression(sb, hash);
                sb.Remove(sb.Length - 1, 1);
                return sb.ToString();
            }

            return string.Empty;
        }

        internal static int AppendOperation(StringBuilder sb, int hash, int num, string op,
            DoubleWithEx left, DoubleWithEx right, DoubleWithEx condition)
        {
            if (condition is not null)
                num = condition.ToExpression(sb, hash, num);
            num = left.ToExpression(sb, hash, num);
            num = right.ToExpression(sb, hash, num);
            if (condition is not null)
                sb.AppendFormat("{0}:{1}:{2}:{3}|", op, condition.id, left.id, right.id);
            else
                sb.AppendFormat("{0}:{1}:{2}|", op, left.id, right.id);
            return num;
        }

        internal static int AppendSelection(StringBuilder sb, string select, int operand, int num)
        {
            if (select == "limitDamage")
                throw new NotSupportedException("Custom LimitDamageFunc delegates cannot be exported to a battle script.");
            // Keep a readable unary operation for older script evaluators.
            if (select == "ReverseInt" || select == "ReverseLong")
                sb.AppendFormat("ceil:{0}:{1}|", operand, select);
            else if (select == "TruncateLong")
                sb.AppendFormat("floor:{0}:TruncateLong|", operand);
            else if (select == "NonzeroTotal")
                sb.AppendFormat("max:1:{0}:NonzeroTotal|", operand);
            else if (select == "SetEnergy")
            {
                // Old readers evaluate both clamps and ignore the trailing marker.
                sb.AppendFormat("min:{0}:{1}|max:0:{2}:SetEnergy|", UnitDefine.MAX_ENERGY, operand, num++);
            }
            else
                sb.AppendFormat("{0}:{1}|", select, operand);
            return num;
        }

        public int ToExpression(StringBuilder sb, int hash, int num = 0)
        {
            if (this.hash == hash) return num;
            this.hash = hash;
            if (IntegerSource is LongWithEx integer)
            {
                num = integer.ToExpression(sb, hash, num);
                id = integer.id;
                return num;
            }
            if (pure)
            {
                // Integer leaves can also occur inside a mixed damage expression.
                bool wideInt = value == Math.Truncate(value) && (double)(float)value != value;
                sb.AppendFormat(wideInt ? "pure:{0:R}:WideInt|" : "pure:{0:R}|", value);
            }
            else if (select != null)
            {
                num = op1.ToExpression(sb, hash, num);
                num = AppendSelection(sb, select, op1.id, num);
            }
            else if (op != null)
            {
                num = AppendOperation(sb, hash, num, op, op1, op2, condition);
            }
            else if (rnd != null)
                sb.AppendFormat("{0}|", rnd);
            else throw new NotImplementedException($" this={this} rnd={rnd} op={op} select={select} op1={op1} op2={op2}");
            id = num++;
            return num;
        }
    }
#endif
}
