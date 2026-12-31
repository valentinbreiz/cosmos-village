using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;

/// <summary>
/// One check per runtime feature a game relies on. A check throws when the
/// feature does not work and returns a short detail when it does.
/// </summary>
internal static partial class Checks
{
    private const int GarbageRounds = 200_000;
    private const int WorkerCount = 4;
    private const int WorkerIncrements = 50_000;
    // Waits go through Poll. Eden on Linux refuses SO_RCVTIMEO: it reads the
    // 16-byte timeval as a 4-byte integer and passes that to the host.
    private const int SocketTimeoutUs = 5_000_000;

    private static volatile bool s_stopSpinning;
    private static long s_spins;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int NativeCallback(int value);

    private sealed class Node
    {
        public Node? Next;
        public int Value;
    }

    public static readonly (string Name, Func<string> Run)[] All =
    [
        ("generics-linq", GenericsAndLinq),
        ("exceptions", Exceptions),
        ("gc-live-graph", GcKeepsLiveGraph),
        ("gc-vs-busy-thread", GcStopsBusyThread),
        ("threads", Threads),
        ("async", AsyncTasks),
        ("reflection", ReflectionCreate),
        ("delegate-to-native", DelegateToNative),
        ("static-callback", StaticCallback),
        ("file", FileRoundTrip),
#if !VITA
        ("udp-libnx", UdpThroughLibnx),
#endif
        ("udp", UdpLoopback),
        ("tcp", TcpLoopback),
        ("udp-async", UdpAsync),
    ];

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

    private static string GcStopsBusyThread()
    {
        s_stopSpinning = false;
        s_spins = 0;
        Thread spinner = new(static () =>
        {
            long count = 0;
            while (!s_stopSpinning)
            {
                count++;
            }

            s_spins = count;
        });
        spinner.Start();
        Thread.Sleep(20);

        Stopwatch watch = Stopwatch.StartNew();
        for (int i = 0; i < 10; i++)
        {
            GC.Collect();
        }

        watch.Stop();
        s_stopSpinning = true;
        spinner.Join();
        Require(s_spins > 0, "the busy thread never ran");
        return $"10 collections in {watch.ElapsedMilliseconds} ms";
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

        foreach (Thread worker in workers)
        {
            worker.Join();
        }

        Require(total == WorkerCount * WorkerIncrements, $"total={total}");
        return $"{WorkerCount} threads, {Environment.ProcessorCount} cores";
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
        return instance!.GetType().FullName!;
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
        return "closure called through a C pointer";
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
        return "UnmanagedCallersOnly called through a C pointer";
    }

    private static string FileRoundTrip()
    {
#if VITA
        const string directory = "/ux0:/data/check";
#else
        // The port maps the root of .NET paths to the SD card.
        const string directory = "/switch/check";
#endif
        const string path = directory + "/save.txt";
        Directory.CreateDirectory(directory);
        File.WriteAllText(path, "sauvegarde é");
        string read = File.ReadAllText(path);
        File.Delete(path);
        Require(read == "sauvegarde é", $"read={read}");
        Require(!File.Exists(path), "delete failed");
        return path;
    }

    private static string UdpLoopback()
    {
        using UdpClient receiver = new(new IPEndPoint(IPAddress.Loopback, 0));
        using UdpClient sender = new();
        IPEndPoint target = new(IPAddress.Loopback, ((IPEndPoint)receiver.Client.LocalEndPoint!).Port);
        sender.Send("ping"u8, target);
        Require(receiver.Client.Poll(SocketTimeoutUs, SelectMode.SelectRead), "no datagram");
        IPEndPoint remote = new(IPAddress.Any, 0);
        byte[] data = receiver.Receive(ref remote);
        Require(data.AsSpan().SequenceEqual("ping"u8), "wrong data");
        return $"port {target.Port}";
    }

    private static string UdpAsync()
    {
        using UdpClient receiver = new(new IPEndPoint(IPAddress.Loopback, 0));
        using UdpClient sender = new();
        int port = ((IPEndPoint)receiver.Client.LocalEndPoint!).Port;
        Task<UdpReceiveResult> pending = receiver.ReceiveAsync();
        sender.Send("pong"u8, new IPEndPoint(IPAddress.Loopback, port));
        Require(pending.Wait(TimeSpan.FromMicroseconds(SocketTimeoutUs)), "no datagram");
        Require(pending.Result.Buffer.AsSpan().SequenceEqual("pong"u8), "wrong data");
        return $"port {port}";
    }

    private static string TcpLoopback()
    {
        using TcpListener listener = new(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        using TcpClient client = new();
        client.Connect(IPAddress.Loopback, port);
        using TcpClient server = listener.AcceptTcpClient();
        client.GetStream().Write("hello"u8);
        Require(server.Client.Poll(SocketTimeoutUs, SelectMode.SelectRead), "no data");
        Span<byte> buffer = stackalloc byte[5];
        server.GetStream().ReadExactly(buffer);
        Require(buffer.SequenceEqual("hello"u8), "wrong data");
        return $"port {port}";
    }
}
