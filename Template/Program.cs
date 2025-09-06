using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.RegularExpressions;

namespace Template
{
    public static class Program
    {
        //5
        // 6
        // 96
        // 78
        // 122
        // 696
        // 

        //6
        // 6
        // 7
        // 1
        // 6
        // 


        //2
        // 6
        // 96
        // 

        //6
        // 6
        // 

        private static void SolveA()
        {
            var t = Int();
            for (int i = 0; i < t; i++)
            {
                var x = Str().ToCharArray().Min();
                WriteLine(x);
            }
        }

        private static void SolveB()
        {
        }

        private static void SolveC()
        {
        }

        private static void SolveD()
        {
        }

        private static void SolveE()
        {
        }

        private static void SolveF()
        {
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void Solve()
        {
            SolveA();
        }

        private static bool _localMode = false;
        private static HyperIo io;

        public static void Main(string[] args)
        {
            string programFile = null;
            try
            {
                var tempFile = Directory.GetCurrentDirectory();
                // Go 3 levels up
                var parentDir = Directory.GetParent(tempFile)!.Parent!.Parent!.FullName;

                // Combine with Program.cs
                programFile = Path.Combine(parentDir, "Program.cs");
                _localMode = true;
            }
            catch
            {
                _localMode = false;
            }

            if (_localMode)
            {
                // Parse the source file and run tests
                string code = File.ReadAllText(programFile);
                string targetMethod = ParseTargetMethod(code);
                if (string.IsNullOrEmpty(targetMethod))
                {
                    Console.WriteLine("Error: Could not determine target solve method.");
                    return;
                }

                var tests = ParseTests(code, targetMethod);
                if (tests.Count == 0)
                {
                    Console.WriteLine("No tests found for " + targetMethod);
                    return;
                }

                int passed = 0;
                for (int testNum = 1; testNum <= tests.Count; testNum++)
                {
                    var (input, expected) = tests[testNum - 1];
                    Console.WriteLine($"Running test {testNum} for {targetMethod}...");

                    // Ensure input ends with newline for proper reading
                    if (!input.EndsWith("\n")) input += "\n";

                    using var inputStream = new MemoryStream(Encoding.UTF8.GetBytes(input));
                    using var outputStream = new MemoryStream();
                    io = new HyperIo(inputStream, outputStream);
                    Solve();
                    io.Flush();

                    string actual = Encoding.UTF8.GetString(outputStream.ToArray()).Replace("\r\n", "\n").Trim();
                    expected = expected.Replace("\r\n", "\n").Trim();

                    if (actual == expected)
                    {
                        Console.WriteLine("Passed");
                        passed++;
                    }
                    else
                    {
                        Console.WriteLine("Failed");
                        Console.WriteLine("Input:");
                        Console.WriteLine(input.Trim());
                        Console.WriteLine("Expected:");
                        Console.WriteLine(expected);
                        Console.WriteLine("Actual:");
                        Console.WriteLine(actual);
                        ShowDiff(expected.Split('\n'), actual.Split('\n'));
                    }

                    Console.WriteLine();
                }

                Console.WriteLine($"{passed}/{tests.Count} tests passed.");
            }
            else
            {
                RunOnlineJudge();
                Solve();
                io.Flush();
            }
        }

        private static void RunOnlineJudge()
        {
            var inputStream = Console.OpenStandardInput();
            var outputStream = Console.OpenStandardOutput();
            io = new HyperIo(inputStream, outputStream);
        }

        private static string ParseTargetMethod(string code)
        {
            var match = Regex.Match(code, @"private\s+static\s+void\s+Solve\(\)\s*\{\s*(\w+)\(\);\s*\}");
            return match.Success ? match.Groups[1].Value : null;
        }

        private static List<(string input, string expected)> ParseTests(string code, string methodName)
        {
            var tests = new List<(string, string)>();
            string[] lines = code.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None);

            // Find the line number of the method definition
            int methodLineNum = -1;
            string methodDef = $"private static void {methodName}()";
            for (int i = 0; i < lines.Length; i++)
            {
                if (lines[i].Contains(methodDef))
                {
                    methodLineNum = i;
                    break;
                }
            }

            if (methodLineNum == -1) return tests;

            // Collect comment lines above the method
            var commentContents = new List<string>();
            for (int i = methodLineNum - 1; i >= 0; i--)
            {
                string line = lines[i];
                string trimmed = line.TrimStart();
                if (trimmed.StartsWith("//"))
                {
                    // Extract content after // and trim leading spaces after it
                    int commentIndex = line.IndexOf("//");
                    string content = line.Substring(commentIndex + 2).TrimStart();
                    commentContents.Insert(0, content);
                }
                else
                {
                    break;
                }
            }

            if (commentContents.Count == 0) return tests;

            // Join into full test data
            string fullTestData = string.Join("\n", commentContents);

            // Split into test blocks using 3+ newlines (double blank //)
            var testBlocks = Regex.Split(fullTestData, @"\n{3,}");

            foreach (var block in testBlocks)
            {
                if (string.IsNullOrWhiteSpace(block)) continue;

                // Split each test block into input and expected using exactly 2 newlines (single blank //)
                var parts = Regex.Split(block, @"\n{2}");
                if (parts.Length == 2)
                {
                    string inp = parts[0].Trim();
                    string exp = parts[1].Trim();
                    if (!string.IsNullOrEmpty(inp) && !string.IsNullOrEmpty(exp))
                    {
                        tests.Add((inp, exp));
                    }
                }
            }

            return tests;
        }

        private static void ShowDiff(string[] expLines, string[] actLines)
        {
            Console.WriteLine("Differences:");
            int minLen = Math.Min(expLines.Length, actLines.Length);
            for (int i = 0; i < minLen; i++)
            {
                if (expLines[i] != actLines[i])
                {
                    Console.WriteLine($"Line {i + 1}: Expected '{expLines[i]}' vs Actual '{actLines[i]}'");
                }
            }

            if (expLines.Length > minLen)
            {
                Console.WriteLine("Expected has extra lines:");
                for (int i = minLen; i < expLines.Length; i++)
                {
                    Console.WriteLine(expLines[i]);
                }
            }
            else if (actLines.Length > minLen)
            {
                Console.WriteLine("Actual has extra lines:");
                for (int i = minLen; i < actLines.Length; i++)
                {
                    Console.WriteLine(actLines[i]);
                }
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int Int() => io.Int();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long Long() => io.Long();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double Double() => io.Double();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static string Str() => io.Str();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static string Line() => io.Line();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static char Char() => io.Char();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static char[] CharArray() => io.CharArray();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int[] Ints(int n) => io.IntArray(n);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long[] Longs(int n) => io.LongArray(n);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double[] Doubles(int n) => io.DoubleArray(n);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static string[] Strings(int n) => io.StrArray(n);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int[][] IntGrid(int rows, int cols) => io.IntMatrix(rows, cols);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long[][] LongGrid(int rows, int cols) => io.LongMatrix(rows, cols);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Write<T>(T value) => io.Write(value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Write(this string format, params object[] args) => io.Write(format, args);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteLine<T>(T value) => io.WriteLine(value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteLine() => io.WriteLine();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteLine(string format, params object[] args) => io.WriteLine(format, args);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteLine<T>(this IEnumerable<T> array, string sep = " ") => io.Array(array, sep);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteLine<T>(this T[][] matrix) => io.Matrix(matrix);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Debug<T>(this T value, string name = "Debug") => io.Pretty(value, name);
    }

    public class HyperIo : IDisposable
    {
        private readonly Stream _inputStream, _outputStream;
        private readonly byte[] _inputBuffer = new byte[262144];
        private readonly StringBuilder _outputBuffer = new(131072);
        private int _inputIndex, _inputSize;
        private bool _disposed;

        public HyperIo(Stream input, Stream output)
        {
            _inputStream = input;
            _outputStream = output;
            _inputIndex = _inputSize = 0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private byte ReadByte()
        {
            if (_inputIndex >= _inputSize)
            {
                _inputIndex = 0;
                _inputSize = _inputStream.Read(_inputBuffer, 0, _inputBuffer.Length);
                if (_inputSize <= 0) return 0;
            }

            return _inputBuffer[_inputIndex++];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Int()
        {
            int sign = 1;
            byte b;
            while ((b = ReadByte()) < 48 || b > 57)
            {
                if (b == 45) sign = -1;
                if (b == 0) return 0;
            }

            int result = b - 48;
            while ((b = ReadByte()) >= 48 && b <= 57)
                result = (result << 3) + (result << 1) + (b - 48);
            _inputIndex--;
            return result * sign;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long Long()
        {
            long sign = 1;
            byte b;
            while ((b = ReadByte()) < 48 || b > 57)
            {
                if (b == 45) sign = -1;
                if (b == 0) return 0;
            }

            long result = b - 48;
            while ((b = ReadByte()) >= 48 && b <= 57)
                result = (result << 3) + (result << 1) + (b - 48);
            _inputIndex--;
            return result * sign;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double Double() => double.Parse(Str(), CultureInfo.InvariantCulture);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string Str()
        {
            byte b;
            while ((b = ReadByte()) <= 32)
                if (b == 0)
                    return "";
            var sb = new StringBuilder();
            while (b > 32)
            {
                sb.Append((char)b);
                b = ReadByte();
            }

            _inputIndex--;
            return sb.ToString();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string Line()
        {
            var sb = new StringBuilder();
            byte b;
            while ((b = ReadByte()) != 10 && b != 0)
                if (b != 13)
                    sb.Append((char)b);
            return sb.ToString();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public char Char() => (char)ReadByte();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public char[] CharArray() => Str().ToCharArray();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int[] IntArray(int n)
        {
            var arr = new int[n];
            for (int i = 0; i < n; i++)
                arr[i] = Int();
            return arr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long[] LongArray(int n)
        {
            var arr = new long[n];
            for (int i = 0; i < n; i++)
                arr[i] = Long();
            return arr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double[] DoubleArray(int n)
        {
            var arr = new double[n];
            for (int i = 0; i < n; i++)
                arr[i] = Double();
            return arr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string[] StrArray(int n)
        {
            var arr = new string[n];
            for (int i = 0; i < n; i++)
                arr[i] = Str();
            return arr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int[][] IntMatrix(int rows, int cols)
        {
            var matrix = new int[rows][];
            for (int i = 0; i < rows; i++)
                matrix[i] = IntArray(cols);
            return matrix;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long[][] LongMatrix(int rows, int cols)
        {
            var matrix = new long[rows][];
            for (int i = 0; i < rows; i++)
                matrix[i] = LongArray(cols);
            return matrix;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Write<T>(T value) => _outputBuffer.Append(value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Write(string format, params object[] args) => _outputBuffer.AppendFormat(format, args);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteLine() => _outputBuffer.AppendLine();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteLine<T>(T value) => _outputBuffer.AppendLine(value?.ToString());

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteLine(string format, params object[] args) =>
            _outputBuffer.AppendLine(string.Format(format, args));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Precision(double value, int digits) =>
            _outputBuffer.AppendLine(value.ToString($"F{digits}", CultureInfo.InvariantCulture));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Array<T>(IEnumerable<T> array, string sep = " ") =>
            _outputBuffer.AppendLine(string.Join(sep, array));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Matrix<T>(T[][] matrix) => Array(matrix.Select(row => string.Join(" ", row)));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Pretty<T>(T value, string name = "Value") => Console.Error.WriteLine($" {name}: {value}");

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Flush()
        {
            var bytes = Encoding.UTF8.GetBytes(_outputBuffer.ToString());
            _outputStream.Write(bytes, 0, bytes.Length);
            _outputStream.Flush();
            _outputBuffer.Clear();
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                Flush();
                _inputStream.Dispose();
                _outputStream.Dispose();
                _disposed = true;
            }
        }
    }


    // Other classes and methods are omitted for brevity but should be checked similarly.
    public static class CpExtensions
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T Debug<T>(this T value, string name = "")
        {
            Console.Error.WriteLine($"{name}: {value}");
            return value;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsEven(this int n) => (n & 1) == 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsOdd(this int n) => (n & 1) == 1;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsEven(this long n) => (n & 1) == 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsOdd(this long n) => (n & 1) == 1;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T[] Sort<T>(this T[] arr) where T : IComparable<T>
        {
            Array.Sort(arr);
            return arr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T[] SortDesc<T>(this T[] arr) where T : IComparable<T>
        {
            Array.Sort(arr, (a, b) => b.CompareTo(a));
            return arr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T[] Reverse<T>(this T[] arr)
        {
            Array.Reverse(arr);
            return arr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Swap<T>(ref T a, ref T b) => (a, b) = (b, a);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T Abs<T>(this T value) where T : IComparable<T>
        {
            return value.CompareTo(default(T)) < 0 ? (dynamic)value * -1 : value;
        }
    }

    public static class LegendaryUtils
    {
        public const int Mod = 1000000007;
        public const int Mod2 = 998244353;
        public const long Inf = long.MaxValue / 2;
        public const int Maxn = 2000005;
        public static int N => Program.Int();
        public static (int, int) NN => (Program.Int(), Program.Int());
        public static (int, int, int) NNN => (Program.Int(), Program.Int(), Program.Int());
        public static (int, int, int, int) NNNN => (Program.Int(), Program.Int(), Program.Int(), Program.Int());

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long Pow(this long b, long exp, long mod = Mod)
        {
            long result = 1;
            b %= mod;
            while (exp > 0)
            {
                if ((exp & 1) == 1) result = (result * b) % mod;
                b = (b * b) % mod;
                exp >>= 1;
            }

            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long Inverse(this long a, long mod = Mod) => Pow(a, mod - 2, mod);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long Gcd(this long a, long b)
        {
            while (b != 0) (a, b) = (b, a % b);
            return a;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long Lcm(this long a, long b) => a / Gcd(a, b) * b;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int LowerBound<T>(this T[] arr, T value) where T : IComparable<T>
        {
            int left = 0, right = arr.Length;
            while (left < right)
            {
                int mid = (left + right) >> 1;
                if (arr[mid].CompareTo(value) < 0) left = mid + 1;
                else right = mid;
            }

            return left;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int UpperBound<T>(this T[] arr, T value) where T : IComparable<T>
        {
            int left = 0, right = arr.Length;
            while (left < right)
            {
                int mid = (left + right) >> 1;
                if (arr[mid].CompareTo(value) <= 0) left = mid + 1;
                else right = mid;
            }

            return left;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T[] Fill<T>(int n, T value)
        {
            var arr = new T[n];
            Array.Fill(arr, value);
            return arr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T[] Generate<T>(int n, Func<int, T> func)
        {
            var arr = new T[n];
            for (int i = 0; i < n; i++)
                arr[i] = func(i);
            return arr;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T Max<T>(params T[] values) where T : IComparable<T> => values.Max();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T Min<T>(params T[] values) where T : IComparable<T> => values.Min();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IEnumerable<int> Range(int n) => Enumerable.Range(0, n);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static IEnumerable<int> Range(int start, int count) => Enumerable.Range(start, count);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsPrime(this int n)
        {
            if (n <= 1) return false;
            if (n <= 3) return true;
            if ((n & 1) == 0 || n % 3 == 0) return false;
            for (int i = 5; i * i <= n; i += 6)
                if (n % i == 0 || n % (i + 2) == 0)
                    return false;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsPrime(this long n)
        {
            if (n <= 1) return false;
            if (n <= 3) return true;
            if ((n & 1) == 0 || n % 3 == 0) return false;
            for (long i = 5; i * i <= n; i += 6)
                if (n % i == 0 || n % (i + 2) == 0)
                    return false;
            return true;
        }

        private static readonly long[] _factorials = new long[Maxn];
        private static bool _facInitialized = false;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long Factorial(int n)
        {
            if (!_facInitialized)
            {
                _factorials[0] = 1;
                for (int i = 1; i < Maxn; i++)
                    _factorials[i] = (_factorials[i - 1] * i) % Mod;
                _facInitialized = true;
            }

            return _factorials[n];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long nCr(int n, int r, long mod = Mod)
        {
            if (r > n || r < 0) return 0;
            if (r == 0 || r == n) return 1;
            return (Factorial(n) * Inverse(Factorial(r), mod) % mod * Inverse(Factorial(n - r), mod)) % mod;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long nPr(int n, int r, long mod = Mod)
        {
            if (r > n || r < 0) return 0;
            return (Factorial(n) * Inverse(Factorial(n - r), mod)) % mod;
        }
    }

    public struct FastBitSet
    {
        private ulong bits;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public FastBitSet(ulong initial = 0) => bits = initial;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Set(int pos) => bits |= (1UL << pos);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Clear(int pos) => bits &= ~(1UL << pos);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Toggle(int pos) => bits ^= (1UL << pos);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Get(int pos) => (bits & (1UL << pos)) != 0;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Count() => System.Numerics.BitOperations.PopCount(bits);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int TrailingZeros() => System.Numerics.BitOperations.TrailingZeroCount(bits);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int LeadingZeros() => System.Numerics.BitOperations.LeadingZeroCount(bits);
    }

    public class UltraFastBIT
    {
        private readonly long[] tree;
        private readonly int n;

        public UltraFastBIT(int size)
        {
            n = size;
            tree = new long[n + 1];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Update(int i, long delta)
        {
            for (++i; i <= n; i += i & -i)
                tree[i] += delta;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long Query(int i)
        {
            long sum = 0;
            for (++i; i > 0; i -= i & -i)
                sum += tree[i];
            return sum;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long RangeQuery(int l, int r) => Query(r) - (l > 0 ? Query(l - 1) : 0);
    }

    public class FenwickTree
    {
        private readonly long[] tree;
        private readonly int n;

        public FenwickTree(int size)
        {
            n = size;
            tree = new long[n + 1];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Update(int i, long delta)
        {
            for (++i; i <= n; i += i & -i)
                tree[i] += delta;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long Query(int i)
        {
            long sum = 0;
            for (++i; i > 0; i -= i & -i)
                sum += tree[i];
            return sum;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long RangeQuery(int l, int r) => Query(r) - (l > 0 ? Query(l - 1) : 0);
    }

    public class DisjointSetUnion
    {
        public readonly int[] Parent, Size;
        private int components;

        public DisjointSetUnion(int n)
        {
            Parent = new int[n];
            for (int i = 0; i < n; i++) Parent[i] = i;
            Size = LegendaryUtils.Fill(n, 1);
            components = n;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int Find(int x) => Parent[x] == x ? x : Parent[x] = Find(Parent[x]);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Union(int x, int y)
        {
            int px = Find(x), py = Find(y);
            if (px == py) return false;
            if (Size[px] < Size[py]) (px, py) = (py, px);
            Parent[py] = px;
            Size[px] += Size[py];
            components--;
            return true;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool Connected(int x, int y) => Find(x) == Find(y);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int GetSize(int x) => Size[Find(x)];

        public int Components => components;
    }

    public class UltraFastSegmentTree
    {
        private readonly long[] tree;
        private readonly int n;

        public UltraFastSegmentTree(int size)
        {
            n = 1;
            while (n < size) n <<= 1;
            tree = new long[2 * n];
        }

        public UltraFastSegmentTree(long[] arr) : this(arr.Length)
        {
            for (int i = 0; i < arr.Length; i++)
                tree[n + i] = arr[i];
            for (int i = n - 1; i > 0; i--)
                tree[i] = tree[2 * i] + tree[2 * i + 1];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Set(int pos, long val)
        {
            pos += n;
            tree[pos] = val;
            while (pos > 1)
            {
                pos >>= 1;
                tree[pos] = tree[2 * pos] + tree[2 * pos + 1];
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long Query(int l, int r)
        {
            long res = 0;
            l += n;
            r += n;
            while (l <= r)
            {
                if ((l & 1) == 1) res += tree[l++];
                if ((r & 1) == 0) res += tree[r--];
                l >>= 1;
                r >>= 1;
            }

            return res;
        }
    }

    public class SegmentTree
    {
        private readonly long[] tree;
        private readonly int n;

        public SegmentTree(int size)
        {
            n = 1;
            while (n < size) n <<= 1;
            tree = new long[2 * n];
        }

        public SegmentTree(long[] arr) : this(arr.Length)
        {
            for (int i = 0; i < arr.Length; i++)
                tree[n + i] = arr[i];
            for (int i = n - 1; i > 0; i--)
                tree[i] = tree[2 * i] + tree[2 * i + 1];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Set(int pos, long val)
        {
            pos += n;
            tree[pos] = val;
            while (pos > 1)
            {
                pos >>= 1;
                tree[pos] = tree[2 * pos] + tree[2 * pos + 1];
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long Query(int l, int r)
        {
            long res = 0;
            l += n;
            r += n;
            while (l <= r)
            {
                if ((l & 1) == 1) res += tree[l++];
                if ((r & 1) == 0) res += tree[r--];
                l >>= 1;
                r >>= 1;
            }

            return res;
        }
    }

    public static class GraphUtils
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static List<int>[] AdjacencyList(int n)
        {
            var graph = new List<int>[n];
            for (int i = 0; i < n; i++)
                graph[i] = new List<int>();
            return graph;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void AddEdge(this List<int>[] graph, int u, int v, bool bidirectional = true)
        {
            graph[u].Add(v);
            if (bidirectional) graph[v].Add(u);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int[] BFS(this List<int>[] graph, int start)
        {
            int n = graph.Length;
            var dist = LegendaryUtils.Fill(n, -1);
            var queue = new Queue<int>();
            dist[start] = 0;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int u = queue.Dequeue();
                foreach (int v in graph[u])
                {
                    if (dist[v] == -1)
                    {
                        dist[v] = dist[u] + 1;
                        queue.Enqueue(v);
                    }
                }
            }

            return dist;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool[] DFS(this List<int>[] graph, int start)
        {
            var visited = new bool[graph.Length];
            var stack = new Stack<int>();
            stack.Push(start);
            while (stack.Count > 0)
            {
                int u = stack.Pop();
                if (visited[u]) continue;
                visited[u] = true;
                foreach (int v in graph[u])
                    if (!visited[v])
                        stack.Push(v);
            }

            return visited;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static List<int> TopologicalSort(this List<int>[] graph)
        {
            int n = graph.Length;
            var indegree = new int[n];
            var result = new List<int>();
            var queue = new Queue<int>();
            for (int u = 0; u < n; u++)
                foreach (int v in graph[u])
                    indegree[v]++;
            for (int i = 0; i < n; i++)
                if (indegree[i] == 0)
                    queue.Enqueue(i);
            while (queue.Count > 0)
            {
                int u = queue.Dequeue();
                result.Add(u);
                foreach (int v in graph[u])
                {
                    indegree[v]--;
                    if (indegree[v] == 0)
                        queue.Enqueue(v);
                }
            }

            return result.Count == n ? result : new List<int>();
        }
    }

    public static class StringUtils
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int[] ZFunction(this string s)
        {
            int n = s.Length;
            var z = new int[n];
            for (int i = 1, l = 0, r = 0; i < n; ++i)
            {
                if (i <= r) z[i] = Math.Min(r - i + 1, z[i - l]);
                while (i + z[i] < n && s[z[i]] == s[i + z[i]]) ++z[i];
                if (i + z[i] - 1 > r)
                {
                    l = i;
                    r = i + z[i] - 1;
                }
            }

            return z;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int[] KMPTable(this string pattern)
        {
            int m = pattern.Length;
            var lps = new int[m];
            int len = 0, i = 1;
            while (i < m)
            {
                if (pattern[i] == pattern[len])
                {
                    len++;
                    lps[i] = len;
                    i++;
                }
                else
                {
                    if (len != 0) len = lps[len - 1];
                    else
                    {
                        lps[i] = 0;
                        i++;
                    }
                }
            }

            return lps;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static List<int> KMPSearch(this string text, string pattern)
        {
            var matches = new List<int>();
            var lps = pattern.KMPTable();
            int i = 0, j = 0;
            while (i < text.Length)
            {
                if (text[i] == pattern[j])
                {
                    i++;
                    j++;
                }

                if (j == pattern.Length)
                {
                    matches.Add(i - j);
                    j = lps[j - 1];
                }
                else if (i < text.Length && text[i] != pattern[j])
                {
                    if (j != 0) j = lps[j - 1];
                    else i++;
                }
            }

            return matches;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long PolynomialHash(this string s, long p = 31, long mod = LegendaryUtils.Mod)
        {
            long hash = 0, pow = 1;
            foreach (char c in s)
            {
                hash = (hash + (c - 'a' + 1) * pow) % mod;
                pow = (pow * p) % mod;
            }

            return hash;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long[] PrefixHash(this string s, long p = 31, long mod = LegendaryUtils.Mod)
        {
            int n = s.Length;
            var hash = new long[n + 1];
            var pow = new long[n + 1];
            pow[0] = 1;
            for (int i = 0; i < n; i++)
            {
                hash[i + 1] = (hash[i] + (s[i] - 'a' + 1) * pow[i]) % mod;
                pow[i + 1] = (pow[i] * p) % mod;
            }

            return hash;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static bool IsPalindrome(this string s)
        {
            int left = 0, right = s.Length - 1;
            while (left < right)
            {
                if (s[left] != s[right]) return false;
                left++;
                right--;
            }

            return true;
        }
    }

    public struct Pair<T1, T2> : IComparable<Pair<T1, T2>>
        where T1 : IComparable<T1>
        where T2 : IComparable<T2>
    {
        public T1 First;
        public T2 Second;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Pair(T1 first, T2 second)
        {
            First = first;
            Second = second;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int CompareTo(Pair<T1, T2> other)
        {
            int cmp = First.CompareTo(other.First);
            return cmp != 0 ? cmp : Second.CompareTo(other.Second);
        }

        public override string ToString() => $"({First}, {Second})";
    }

    public struct Matrix
    {
        public long[,] Data;
        public int Size;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Matrix(int size)
        {
            Size = size;
            Data = new long[size, size];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Matrix operator *(Matrix a, Matrix b)
        {
            var result = new Matrix(a.Size);
            for (int i = 0; i < a.Size; i++)
            for (int j = 0; j < a.Size; j++)
            for (int k = 0; k < a.Size; k++)
                result.Data[i, j] = (result.Data[i, j] + a.Data[i, k] * b.Data[k, j]) % LegendaryUtils.Mod;
            return result;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static Matrix Power(Matrix matrix, long exp)
        {
            var result = new Matrix(matrix.Size);
            for (int i = 0; i < matrix.Size; i++)
                result.Data[i, i] = 1;
            while (exp > 0)
            {
                if ((exp & 1) == 1) result = result * matrix;
                matrix = matrix * matrix;
                exp >>= 1;
            }

            return result;
        }
    }
}