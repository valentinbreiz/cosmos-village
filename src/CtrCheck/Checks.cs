using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

/// <summary>
/// The checks of the Switch program, for NativeAOT-LLVM on the 3DS and the Vita.
/// The C host calls <see cref="Run"/>.
/// The FILES and SOCKETS symbols add the APIs that the SDK may not link.
/// </summary>
internal static class Checks
{
    private const int Success = 100;
    private const int GarbageRounds = 20_000;
    private const int WorkerCount = 3;
    private const int WorkerIncrements = 10_000;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int NativeCallback(int value);

    private sealed class Node
    {
        public Node? Next;
        public int Value;
    }

    /// <summary>The host's output: the top screen and sdmc:/smoke.log.</summary>
    [DllImport("__Internal", EntryPoint = "smoke_write")]
    private static extern unsafe void HostWrite(char* text, int length);

    [UnmanagedCallersOnly(EntryPoint = "package_smoke_run")]
    public static unsafe int Run()
    {
        (string Name, Func<string> Check)[] checks =
        [
            ("generics-linq", GenericsAndLinq),
            ("exceptions", Exceptions),
            ("gc-live-graph", GcKeepsLiveGraph),
            ("threads", Threads),
            ("async", AsyncTasks),
            ("reflection", ReflectionCreate),
            ("delegate-to-native", DelegateToNative),
            ("static-callback", StaticCallback),
#if FILES
            ("file", FileRoundTrip),
#endif
#if SOCKETS
            ("udp", UdpLoopback),
#endif
        ];

#if VITA
        const string console = "PS Vita";
#else
        const string console = "3DS";
#endif
        Report($"C# on {console}, .NET {Environment.Version}, {sizeof(nint) * 8} bits");
        int passed = 0;
        foreach ((string name, Func<string> check) in checks)
        {
            try
            {
                string detail = check();
                passed++;
                Report($"OK {name}: {detail}");
            }
            catch (Exception error)
            {
                Report($"FAIL {name}: {error.GetType().Name}: {error.Message}");
            }
        }

        Report($"DONE {passed}/{checks.Length}");
        return passed == checks.Length ? Success : passed;
    }

    private static unsafe void Report(string line)
    {
        string text = line + "\n";
        fixed (char* pointer = text)
        {
            HostWrite(pointer, text.Length);
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new InvalidOperationException(message);
        }
    }

    private static string GenericsAndLinq()
    {
        Dictionary<string, List<int>> map = new() { ["a"] = [3, 1, 2], ["b"] = [9] };
        int sum = map.Values.SelectMany(v => v).Where(v => v > 1).Sum();
        Require(sum == 14, $"sum={sum}");
        return $"sum={sum}";
    }

    private static string Exceptions()
    {
        bool finallyRan = false;
        try
        {
            try
            {
                object text = "x";
                _ = (int[])text;
            }
            finally
            {
                finallyRan = true;
            }
        }
        catch (InvalidCastException) when (finallyRan is false)
        {
            // The filter runs before the finally block, so this is the expected handler.
        }

        Require(finallyRan, "finally did not run");
        return "filter and finally";
    }

    private static string GcKeepsLiveGraph()
    {
        Node head = new() { Value = 0 };
        Node tail = head;
        for (int i = 1; i <= 1000; i++)
        {
            tail.Next = new Node { Value = i };
            tail = tail.Next;
        }

        int before = GC.CollectionCount(0);
        for (int i = 0; i < GarbageRounds; i++)
        {
            Consume(new byte[256]);
        }

        GC.Collect();
        int collections = GC.CollectionCount(0) - before;
        int sum = 0;
        for (Node? node = head; node is not null; node = node.Next)
        {
            sum += node.Value;
        }

        Require(sum == 500_500, $"sum={sum}");
        return $"{collections} collections, max gen {GC.MaxGeneration}";
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Consume(byte[] data)
    {
        data[0] = 1;
    }

    private static string Threads()
    {
        object gate = new();
        int total = 0;
        Thread[] workers = new Thread[WorkerCount];
        for (int i = 0; i < workers.Length; i++)
        {
            workers[i] = new Thread(() =>
            {
                for (int n = 0; n < WorkerIncrements; n++)
                {
                    lock (gate)
                    {
                        total++;
                    }
                }
            });
            workers[i].Start();
        }

        GC.Collect();
        foreach (Thread worker in workers)
        {
            worker.Join();
        }

        Require(total == WorkerCount * WorkerIncrements, $"total={total}");
        return $"{WorkerCount} threads";
    }

    private static string AsyncTasks()
    {
        int result = AddAsync(20, 22).GetAwaiter().GetResult();
        Require(result == 42, $"result={result}");
        return "Task.Run and Task.Delay";
    }

    private static async Task<int> AddAsync(int left, int right)
    {
        await Task.Delay(10);
        return await Task.Run(() => left + right);
    }

    private static string ReflectionCreate()
    {
        object? instance = Activator.CreateInstance(typeof(StringBuilder));
        Require(instance is StringBuilder, "no instance");
        return instance!.GetType().Name;
    }

    private static unsafe string DelegateToNative()
    {
        int offset = 40;
        NativeCallback callback = value => value + offset;
        delegate* unmanaged[Cdecl]<int, int> pointer =
            (delegate* unmanaged[Cdecl]<int, int>)Marshal.GetFunctionPointerForDelegate(callback);
        int result = pointer(2);
        GC.KeepAlive(callback);
        Require(result == 42, $"result={result}");
        return "closure via C pointer";
    }

    [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
    private static int AddForty(int value)
    {
        return value + 40;
    }

    private static unsafe string StaticCallback()
    {
        delegate* unmanaged[Cdecl]<int, int> pointer = &AddForty;
        int result = pointer(2);
        Require(result == 42, $"result={result}");
        return "UnmanagedCallersOnly";
    }

#if FILES
    private static string FileRoundTrip()
    {
        const string path = "/check-save.txt";
        File.WriteAllText(path, "save");
        string read = File.ReadAllText(path);
        File.Delete(path);
        Require(read == "save", $"read={read}");
        return path;
    }
#endif

#if SOCKETS
    private static string UdpLoopback()
    {
        using System.Net.Sockets.UdpClient receiver = new(new System.Net.IPEndPoint(System.Net.IPAddress.Loopback, 0));
        using System.Net.Sockets.UdpClient sender = new();
        System.Net.IPEndPoint target = (System.Net.IPEndPoint)receiver.Client.LocalEndPoint!;
        sender.Send("ping"u8, target);
        System.Net.IPEndPoint? remote = null;
        Require(receiver.Receive(ref remote).Length == 4, "wrong data");
        return $"port {target.Port}";
    }
#endif
}
