using System.Globalization;
using System.Runtime.CompilerServices;
using System.Text;

namespace Template
{
    public static class Program
    {
        private static void SolveA()
        {
            var t = ReadInt32();
            for (int i = 0; i < t; i++)
            {
                var x = ReadCharArray().Min();
                WriteLine(x);
            }
        }


        private static void SolveB()
        {
            var t = ReadInt32();
            for (int _ = 0; _ < t; _++)
            {
                var n = ReadInt32();
                var k = ReadInt32();
                var a = ReadInt32Array(n);
                var hikeStateMachine = new HikeStateMachineV2(k);

                foreach (var d in a)
                {
                    var weatherEvent = d == 1 ? WeatherEvent.Rain : WeatherEvent.Sunny;
                    hikeStateMachine.ProcessEvent(weatherEvent);
                }

                WriteLine(hikeStateMachine.PeaksClimbed);
            }
        }

        private class HikeStateSimple(int k)
        {
            private State _state;
            private int _climbingDay;
            public int PeaksClimbed;
            public bool IsRested = true;

            private enum State : byte
            {
                RestDay,
                Hiking,
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void Update(bool isRaining)
            {
                switch (_state)
                {
                    case State.RestDay:
                        if (IsRested && !isRaining) Hike();
                        else Rest();
                        break;
                    case State.Hiking:
                        if (!isRaining) Hike();
                        else
                        {
                            Rest();
                            _climbingDay = 0;
                        }

                        break;
                    default:
                        throw new ArgumentOutOfRangeException();
                }
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private void Rest()
            {
                IsRested = true;
                _state = State.RestDay;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private void Hike()
            {
                _state = State.Hiking;
                _climbingDay++;
                IsRested = false;
                if (_climbingDay == k)
                {
                    PeaksClimbed++;
                    _climbingDay = 0;
                    _state = State.RestDay;
                }
            }
        }

// Events that drive state transitions
        public enum WeatherEvent
        {
            Sunny,
            Rain
        }

// States in the hiking state machine
        public enum HikeState : byte
        {
            Available, // Can start hiking (rested and ready)
            Hiking, // Currently on a multi-day hike
            MandatoryRest // Must rest after completing a hike
        }

        public class HikeStateMachine
        {
            private readonly int _daysRequiredForPeak;
            private HikeState _currentState;
            private int _consecutiveHikingDays;

            public int PeaksClimbed { get; private set; }

            // State transition table following academic FSM design
            // Maps (CurrentState, Event) -> (NextState, Action)
            private static readonly
                Dictionary<(HikeState, WeatherEvent), (HikeState nextState, Action<HikeStateMachine> action)>
                TransitionTable = new()
                {
                    // From Available state
                    {
                        (HikeState.Available, WeatherEvent.Sunny),
                        (HikeState.Hiking, machine => machine.StartOrContinueHiking())
                    },
                    {
                        (HikeState.Available, WeatherEvent.Rain),
                        (HikeState.Available, machine => machine.StayAvailable())
                    },

                    // From Hiking state  
                    {
                        (HikeState.Hiking, WeatherEvent.Sunny),
                        (HikeState.Hiking, machine => machine.StartOrContinueHiking())
                    },
                    { (HikeState.Hiking, WeatherEvent.Rain), (HikeState.Available, machine => machine.AbortHike()) },

                    // From MandatoryRest state
                    {
                        (HikeState.MandatoryRest, WeatherEvent.Sunny),
                        (HikeState.Available, machine => machine.FinishRest())
                    },
                    {
                        (HikeState.MandatoryRest, WeatherEvent.Rain),
                        (HikeState.Available, machine => machine.FinishRest())
                    },
                };

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public HikeStateMachine(int daysRequiredForPeak)
            {
                _daysRequiredForPeak = daysRequiredForPeak;
                _currentState = HikeState.Available;
                _consecutiveHikingDays = 0;
                PeaksClimbed = 0;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void ProcessEvent(WeatherEvent weatherEvent)
            {
                var key = (_currentState, weatherEvent);

                if (!TransitionTable.TryGetValue(key, out var transition))
                {
                    throw new InvalidOperationException(
                        $"No transition defined for state {_currentState} and event {weatherEvent}");
                }

                // Execute the action (may modify state and trigger further transitions)
                transition.action(this);

                // Transition to next state (unless action already changed it)
                if (_currentState == key.Item1) // Only transition if action didn't already change state
                {
                    _currentState = transition.nextState;
                }
            }

            // Action methods encapsulating the behavior for each transition
            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private void StartOrContinueHiking()
            {
                _consecutiveHikingDays++;

                // Check if we've completed the required hiking days
                if (_consecutiveHikingDays == _daysRequiredForPeak)
                {
                    PeaksClimbed++;
                    _consecutiveHikingDays = 0;
                    _currentState = HikeState.MandatoryRest; // Override transition - must rest after peak
                }
                // else: stay in Hiking state, let normal transition handle it
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private void StayAvailable()
            {
                // No action needed - already available and weather is bad
                // Normal state transition will keep us in Available state
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private void AbortHike()
            {
                _consecutiveHikingDays = 0;
                // Normal transition will move us back to Available state
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private void FinishRest()
            {
                // Rest period is over - normal transition will move us to Available state
            }
        }

        public enum HikeActionType
        {
            None,
            StartOrContinueHiking,
            AbortHike,
            FinishRest
        }

        [method: MethodImpl(MethodImplOptions.AggressiveInlining)]
        public class HikeStateMachineV2(int daysRequiredForPeak)
        {
            private HikeState _currentState = HikeState.Available;
            private int _consecutiveHikingDays;

            public int PeaksClimbed { get; private set; }

            // A struct to define a single, immutable transition rule.
            // Being a struct in an array ensures cache-friendly contiguous memory layout.
            private readonly struct Transition(HikeState current, WeatherEvent ev, HikeState next, HikeActionType act)
            {
                public readonly HikeState CurrentState = current;
                public readonly WeatherEvent WeatherEvent = ev;
                public readonly HikeState NextState = next;
                public readonly HikeActionType Action = act;
            }

            // --- THE DEFINITIVE TRANSITION TABLE ---
            // Declarative, easy to read, and memory-efficient for sparse definitions.
            // Each line is a complete, self-contained rule. Adding/removing transitions
            // is trivial and safe.
            private static readonly Transition[] TransitionTable =
            {
                // CurrentState        Event              NextState          Action
                new(HikeState.Available, WeatherEvent.Sunny, HikeState.Hiking, HikeActionType.StartOrContinueHiking),
                new(HikeState.Available, WeatherEvent.Rain, HikeState.Available, HikeActionType.None),
                new(HikeState.Hiking, WeatherEvent.Sunny, HikeState.Hiking, HikeActionType.StartOrContinueHiking),
                new(HikeState.Hiking, WeatherEvent.Rain, HikeState.Available, HikeActionType.AbortHike),
                new(HikeState.MandatoryRest, WeatherEvent.Sunny, HikeState.Available, HikeActionType.FinishRest),
                new(HikeState.MandatoryRest, WeatherEvent.Rain, HikeState.Available, HikeActionType.FinishRest),
            };

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void ProcessEvent(WeatherEvent weatherEvent)
            {
                // The lookup is a tight, cache-friendly loop. For a reasonable number
                // of transitions (< 50-100), this often outperforms more complex lookups.
                foreach (ref readonly var transition in TransitionTable.AsSpan())
                {
                    if (transition.CurrentState == _currentState && transition.WeatherEvent == weatherEvent)
                    {
                        var originalState = _currentState;

                        ExecuteAction(transition.Action);

                        // Transition to the next state ONLY if the action didn't already
                        // override it (e.g., reaching the peak forces a REST state).
                        if (_currentState == originalState)
                        {
                            _currentState = transition.NextState;
                        }

                        return; // Transition found and processed.
                    }
                }

                throw new InvalidOperationException(
                    $"No transition defined for state {_currentState} and event {weatherEvent}");
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private void ExecuteAction(HikeActionType actionType)
            {
                switch (actionType)
                {
                    case HikeActionType.StartOrContinueHiking:
                        _consecutiveHikingDays++;
                        if (_consecutiveHikingDays == daysRequiredForPeak)
                        {
                            PeaksClimbed++;
                            _consecutiveHikingDays = 0;
                            _currentState = HikeState.MandatoryRest; // Action overrides next state
                        }

                        break;
                    case HikeActionType.AbortHike:
                        _consecutiveHikingDays = 0;
                        break;
                    case HikeActionType.FinishRest:
                    case HikeActionType.None:
                        // No operation needed.
                        break;
                }
            }
        }

        private static void SolveBBtree()
        {
            var t = ReadInt32();
            for (int _ = 0; _ < t; _++)
            {
                var n = ReadInt32();
                var k = ReadInt32();
                var a = ReadInt32Array(n);

                // Test all three approaches
                var behaviorTreeSolver = new BehaviorTreeHikingSolver(k);
                // var utilityAISolver = new UtilityAIHikingSolver(k);
                // var goalOrientedSolver = new GOAPHikingSolver(k);

                foreach (var d in a)
                {
                    var isRaining = d == 1;
                    behaviorTreeSolver.ProcessDay(isRaining);
                    // utilityAISolver.ProcessDay(isRaining);
                    // goalOrientedSolver.ProcessDay(isRaining);
                }

                WriteLine(behaviorTreeSolver.PeaksClimbed);
                // All should produce the same result
                // WriteLine($"BT: {behaviorTreeSolver.PeaksClimbed}, UAI: {utilityAISolver.PeaksClimbed}, GOAP: {goalOrientedSolver.PeaksClimbed}");
            }
        }

        private static void SolveBUtilityAIHiking()
        {
            var t = ReadInt32();
            for (int _ = 0; _ < t; _++)
            {
                var n = ReadInt32();
                var k = ReadInt32();
                var a = ReadInt32Array(n);

                // Test all three approaches
                // var behaviorTreeSolver = new BehaviorTreeHikingSolver(k);
                var utilityAISolver = new UtilityAIHikingSolver(k);
                // var goalOrientedSolver = new GOAPHikingSolver(k);

                foreach (var d in a)
                {
                    var isRaining = d == 1;
                    // behaviorTreeSolver.ProcessDay(isRaining);
                    utilityAISolver.ProcessDay(isRaining);
                    // goalOrientedSolver.ProcessDay(isRaining);
                }

                WriteLine(utilityAISolver.PeaksClimbed);
                // All should produce the same result
                // WriteLine($"BT: {behaviorTreeSolver.PeaksClimbed}, UAI: {utilityAISolver.PeaksClimbed}, GOAP: {goalOrientedSolver.PeaksClimbed}");
            }
        }
        
        


// ============================================
// 1. BEHAVIOR TREE APPROACH
// ============================================

        public enum BTNodeResult
        {
            Success,
            Failure,
            Running
        }

        public abstract class BTNode
        {
            public abstract BTNodeResult Execute(BehaviorTreeHikingSolver context);
        }

// Composite nodes
        public class SelectorNode : BTNode
        {
            private readonly List<BTNode> _children = new();

            public SelectorNode(params BTNode[] children)
            {
                _children.AddRange(children);
            }

            public override BTNodeResult Execute(BehaviorTreeHikingSolver context)
            {
                foreach (var child in _children)
                {
                    var result = child.Execute(context);
                    if (result == BTNodeResult.Success || result == BTNodeResult.Running)
                        return result;
                }

                return BTNodeResult.Failure;
            }
        }

        public class SequenceNode : BTNode
        {
            private readonly List<BTNode> _children = new();

            public SequenceNode(params BTNode[] children)
            {
                _children.AddRange(children);
            }

            public override BTNodeResult Execute(BehaviorTreeHikingSolver context)
            {
                foreach (var child in _children)
                {
                    var result = child.Execute(context);
                    if (result == BTNodeResult.Failure || result == BTNodeResult.Running)
                        return result;
                }

                return BTNodeResult.Success;
            }
        }

// Condition nodes
        public class IsRainingCondition : BTNode
        {
            public override BTNodeResult Execute(BehaviorTreeHikingSolver context)
            {
                return context.IsCurrentlyRaining ? BTNodeResult.Success : BTNodeResult.Failure;
            }
        }

        public class IsRestingCondition : BTNode
        {
            public override BTNodeResult Execute(BehaviorTreeHikingSolver context)
            {
                return context.IsResting ? BTNodeResult.Success : BTNodeResult.Failure;
            }
        }

        public class IsHikingCondition : BTNode
        {
            public override BTNodeResult Execute(BehaviorTreeHikingSolver context)
            {
                return context.IsHiking ? BTNodeResult.Success : BTNodeResult.Failure;
            }
        }

        public class NeedsRestCondition : BTNode
        {
            public override BTNodeResult Execute(BehaviorTreeHikingSolver context)
            {
                return context.NeedsRest ? BTNodeResult.Success : BTNodeResult.Failure;
            }
        }

// Action nodes
        public class RestAction : BTNode
        {
            public override BTNodeResult Execute(BehaviorTreeHikingSolver context)
            {
                context.Rest();
                return BTNodeResult.Success;
            }
        }

        public class StartHikeAction : BTNode
        {
            public override BTNodeResult Execute(BehaviorTreeHikingSolver context)
            {
                context.StartHike();
                return BTNodeResult.Success;
            }
        }

        public class ContinueHikeAction : BTNode
        {
            public override BTNodeResult Execute(BehaviorTreeHikingSolver context)
            {
                context.ContinueHike();
                return BTNodeResult.Success;
            }
        }

        public class AbortHikeAction : BTNode
        {
            public override BTNodeResult Execute(BehaviorTreeHikingSolver context)
            {
                context.AbortHike();
                return BTNodeResult.Success;
            }
        }

        public class BehaviorTreeHikingSolver
        {
            private readonly int _daysToClimbPeak;
            private readonly BTNode _rootNode;

            public bool IsCurrentlyRaining { get; private set; }
            public bool IsResting { get; private set; } = true;
            public bool IsHiking => _currentHikingDays > 0;
            public bool NeedsRest { get; private set; } = false;
            public int PeaksClimbed { get; private set; }

            private int _currentHikingDays;

            public BehaviorTreeHikingSolver(int daysToClimbPeak)
            {
                _daysToClimbPeak = daysToClimbPeak;

                // Build behavior tree: Root selector chooses between different behaviors
                _rootNode = new SelectorNode(
                    // Priority 1: If it's raining, handle rain
                    new SequenceNode(
                        new IsRainingCondition(),
                        new SelectorNode(
                            // If hiking, abort hike and rest
                            new SequenceNode(new IsHikingCondition(), new AbortHikeAction()),
                            // Otherwise just rest
                            new RestAction()
                        )
                    ),
                    // Priority 2: If needs mandatory rest, rest
                    new SequenceNode(
                        new NeedsRestCondition(),
                        new RestAction()
                    ),
                    // Priority 3: If currently hiking, continue
                    new SequenceNode(
                        new IsHikingCondition(),
                        new ContinueHikeAction()
                    ),
                    // Priority 4: If resting and sunny, start hiking
                    new SequenceNode(
                        new IsRestingCondition(),
                        new StartHikeAction()
                    )
                );
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void ProcessDay(bool isRaining)
            {
                IsCurrentlyRaining = isRaining;
                _rootNode.Execute(this);
            }

            public void Rest()
            {
                IsResting = true;
                NeedsRest = false;
                _currentHikingDays = 0;
            }

            public void StartHike()
            {
                IsResting = false;
                _currentHikingDays = 1;
                CheckForPeakCompletion();
            }

            public void ContinueHike()
            {
                _currentHikingDays++;
                CheckForPeakCompletion();
            }

            public void AbortHike()
            {
                _currentHikingDays = 0;
                Rest();
            }

            private void CheckForPeakCompletion()
            {
                if (_currentHikingDays == _daysToClimbPeak)
                {
                    PeaksClimbed++;
                    _currentHikingDays = 0;
                    NeedsRest = true; // Must rest after completing peak
                }
            }
        }

// ============================================
// 2. UTILITY AI APPROACH
// ============================================

        public class UtilityAIHikingSolver
        {
            private readonly int _daysToClimbPeak;

            public int PeaksClimbed { get; private set; }

            private bool _isRaining;
            private bool _isResting = true;
            private bool _needsRest = false;
            private int _currentHikingDays;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public UtilityAIHikingSolver(int daysToClimbPeak)
            {
                _daysToClimbPeak = daysToClimbPeak;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void ProcessDay(bool isRaining)
            {
                _isRaining = isRaining;

                // Calculate utility scores for each possible action
                var actions = new[]
                {
                    new { Action = "Rest", Utility = CalculateRestUtility() },
                    new { Action = "StartHike", Utility = CalculateStartHikeUtility() },
                    new { Action = "ContinueHike", Utility = CalculateContinueHikeUtility() },
                    new { Action = "AbortHike", Utility = CalculateAbortHikeUtility() }
                };

                // Choose action with highest utility
                var bestAction = actions.MaxBy(arg => arg.Utility);

                switch (bestAction.Action)
                {
                    case "Rest": Rest(); break;
                    case "StartHike": StartHike(); break;
                    case "ContinueHike": ContinueHike(); break;
                    case "AbortHike": AbortHike(); break;
                }
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private float CalculateRestUtility()
            {
                float utility = 0f;

                // High utility if we need rest or it's raining
                if (_needsRest) utility += 100f;
                if (_isRaining) utility += 80f;
                if (_isResting && !_isRaining) utility -= 20f; // Prefer action when possible

                return utility;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private float CalculateStartHikeUtility()
            {
                float utility = 0f;

                if (!_isResting) return -1000f; // Can't start if not resting
                if (_needsRest) return -1000f; // Can't start if needs rest
                if (_isRaining) return -1000f; // Can't start in rain

                utility += 50f; // Base utility for starting hike
                utility += (float)(_daysToClimbPeak - _currentHikingDays) * 10f; // Prefer when more days needed

                return utility;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private float CalculateContinueHikeUtility()
            {
                float utility = 0f;

                if (_currentHikingDays == 0) return -1000f; // Can't continue if not hiking
                if (_isRaining) return -1000f; // Can't continue in rain

                utility += 100f; // High utility - don't waste progress
                // utility += _currentHikingDays * 20f; // Higher utility with more invested days

                return utility;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private float CalculateAbortHikeUtility()
            {
                float utility = 0f;

                if (_currentHikingDays == 0) return -1000f; // Can't abort if not hiking
                if (!_isRaining) return -50f; // Don't abort unless necessary

                utility += 60f; // Necessary when raining

                return utility;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private void Rest()
            {
                _isResting = true;
                _needsRest = false;
                _currentHikingDays = 0;
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private void StartHike()
            {
                _isResting = false;
                _currentHikingDays = 1;
                CheckForPeakCompletion();
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private void ContinueHike()
            {
                _currentHikingDays++;
                CheckForPeakCompletion();
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private void AbortHike()
            {
                _currentHikingDays = 0;
                Rest();
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            private void CheckForPeakCompletion()
            {
                if (_currentHikingDays == _daysToClimbPeak)
                {
                    PeaksClimbed++;
                    _currentHikingDays = 0;
                    _needsRest = true;
                }
            }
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
            SolveBUtilityAIHiking();
        }

        private static bool _isLocalMode = false;
        private static HyperIO _io;

        public static void Main(string[] args)
        {
            try
            {
                var currentDirectory = Directory.GetCurrentDirectory();
                var parentDirectory = Directory.GetParent(currentDirectory)!.Parent!.Parent!.FullName;
                var programFile = Path.Combine(parentDirectory, "input.cs");
                _isLocalMode = true;
            }
            catch
            {
                _isLocalMode = false;
            }

            if (_isLocalMode)
            {
                InitializeIO();
                Solve();
            }
            else
            {
                InitializeIO();
                Solve();
            }

            _io.Flush();
        }

        private static void InitializeIO()
        {
            var inputStream = Console.OpenStandardInput();
            var outputStream = Console.OpenStandardOutput();
            _io = new HyperIO(inputStream, outputStream);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int ReadInt32() => _io.ReadInt32();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long ReadInt64() => _io.ReadInt64();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double ReadDouble() => _io.ReadDouble();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static string ReadString() => _io.ReadString();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static string ReadLine() => _io.ReadLine();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static char ReadChar() => _io.ReadChar();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static char[] ReadCharArray() => _io.ReadCharArray();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int[] ReadInt32Array(int count) => _io.ReadInt32Array(count);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long[] ReadInt64Array(int count) => _io.ReadInt64Array(count);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static double[] ReadDoubleArray(int count) => _io.ReadDoubleArray(count);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static string[] ReadStringArray(int count) => _io.ReadStringArray(count);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static int[][] ReadInt32Matrix(int rows, int cols) => _io.ReadInt32Matrix(rows, cols);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long[][] ReadInt64Matrix(int rows, int cols) => _io.ReadInt64Matrix(rows, cols);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Write<T>(T value) => _io.Write(value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Write(string format, params object[] args) => _io.Write(format, args);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteLine<T>(T value) => _io.WriteLine(value);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteLine() => _io.WriteLine();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteLine(string format, params object[] args) => _io.WriteLine(format, args);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteArray<T>(IEnumerable<T> array, string separator = " ") =>
            _io.WriteArray(array, separator);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void WriteMatrix<T>(T[][] matrix) => _io.WriteMatrix(matrix);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static void Debug<T>(T value, string name = "Debug") => _io.Debug(value, name);
    }

    public class HyperIO : IDisposable
    {
        private readonly Stream _inputStream;
        private readonly Stream _outputStream;
        private readonly byte[] _inputBuffer = new byte[1024 * 10];
        private readonly StringBuilder _outputBuffer = new(1024 * 10);
        private int _inputIndex;
        private int _inputSize;
        private bool _isDisposed;

        public HyperIO(Stream inputStream, Stream outputStream)
        {
            _inputStream = inputStream;
            _outputStream = outputStream;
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
        public int ReadInt32()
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
        public long ReadInt64()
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
        public double ReadDouble() => double.Parse(ReadString(), CultureInfo.InvariantCulture);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string ReadString()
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
        public string ReadLine()
        {
            var sb = new StringBuilder();
            byte b;
            while ((b = ReadByte()) != 10 && b != 0)
                if (b != 13)
                    sb.Append((char)b);
            return sb.ToString();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public char ReadChar() => (char)ReadByte();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public char[] ReadCharArray() => ReadString().ToCharArray();

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int[] ReadInt32Array(int count)
        {
            var array = new int[count];
            for (int i = 0; i < count; i++)
                array[i] = ReadInt32();
            return array;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long[] ReadInt64Array(int count)
        {
            var array = new long[count];
            for (int i = 0; i < count; i++)
                array[i] = ReadInt64();
            return array;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public double[] ReadDoubleArray(int count)
        {
            var array = new double[count];
            for (int i = 0; i < count; i++)
                array[i] = ReadDouble();
            return array;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public string[] ReadStringArray(int count)
        {
            var array = new string[count];
            for (int i = 0; i < count; i++)
                array[i] = ReadString();
            return array;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public int[][] ReadInt32Matrix(int rows, int cols)
        {
            var matrix = new int[rows][];
            for (int i = 0; i < rows; i++)
                matrix[i] = ReadInt32Array(cols);
            return matrix;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public long[][] ReadInt64Matrix(int rows, int cols)
        {
            var matrix = new long[rows][];
            for (int i = 0; i < rows; i++)
                matrix[i] = ReadInt64Array(cols);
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
        public void WritePrecision(double value, int digits) =>
            _outputBuffer.AppendLine(value.ToString($"F{digits}", CultureInfo.InvariantCulture));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteArray<T>(IEnumerable<T> array, string separator = " ") =>
            _outputBuffer.AppendLine(string.Join(separator, array));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void WriteMatrix<T>(T[][] matrix) =>
            WriteArray(matrix.Select(row => string.Join(" ", row)));

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public void Debug<T>(T value, string name = "Value") =>
            Console.Error.WriteLine($" {name}: {value}");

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
            if (!_isDisposed)
            {
                Flush();
                _inputStream.Dispose();
                _outputStream.Dispose();
                _isDisposed = true;
            }
        }
    }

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

    public static class Utils
    {
        public const int Mod = 1000000007;
        public const int Mod2 = 998244353;
        public const long Inf = long.MaxValue / 2;
        public const int Maxn = 2000005;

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
        public static T Max<T>(params T[] values) where T : IComparable<T> => values.Max()!;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static T Min<T>(params T[] values) where T : IComparable<T> => values.Min()!;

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

        private static readonly long[] Factorials = new long[Maxn];
        private static bool _facInitialized = false;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public static long Factorial(int n)
        {
            if (!_facInitialized)
            {
                Factorials[0] = 1;
                for (int i = 1; i < Maxn; i++)
                    Factorials[i] = (Factorials[i - 1] * i) % Mod;
                _facInitialized = true;
            }

            return Factorials[n];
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
            Size = Utils.Fill(n, 1);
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
            var dist = Utils.Fill(n, -1);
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
        public static long PolynomialHash(this string s, long p = 31, long mod = Utils.Mod)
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
        public static long[] PrefixHash(this string s, long p = 31, long mod = Utils.Mod)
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
                result.Data[i, j] = (result.Data[i, j] + a.Data[i, k] * b.Data[k, j]) % Utils.Mod;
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