using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Libnx;

internal static partial class Checks
{
    private const int AfInet = 2;
    private const int SockDgram = 2;
    private const int SockaddrSize = 16;

    /// <summary>
    /// The UDP loopback with the C functions only. It tells a fault of the
    /// .NET port from a fault of the emulator or of the network setup.
    /// </summary>
    private static unsafe string UdpThroughLibnx()
    {
        int receiver = Nx.socket(AfInet, SockDgram, 0);
        Require(receiver >= 0, $"socket: errno {Marshal.GetLastSystemError()}");
        int sender = Nx.socket(AfInet, SockDgram, 0);
        Require(sender >= 0, $"second socket: errno {Marshal.GetLastSystemError()}");

        byte* address = stackalloc byte[SockaddrSize];
        WriteLoopback(new Span<byte>(address, SockaddrSize), 0);
        int bound = Nx.bind(receiver, (sockaddr*)address, SockaddrSize);
        Require(bound == 0, $"bind: errno {Marshal.GetLastSystemError()}");

        uint length = SockaddrSize;
        int named = Nx.getsockname(receiver, (sockaddr*)address, &length);
        Require(named == 0, $"getsockname: errno {Marshal.GetLastSystemError()}");
        ushort port = BinaryPrimitives.ReadUInt16BigEndian(new Span<byte>(address + 2, 2));

        byte* data = stackalloc byte[4] { 1, 2, 3, 4 };
        long sent = Nx.sendto(sender, data, 4, 0, (sockaddr*)address, SockaddrSize);
        Require(sent == 4, $"sendto: {sent}, errno {Marshal.GetLastSystemError()}");

        byte* buffer = stackalloc byte[16];
        long read = Nx.recvfrom(receiver, buffer, 16, 0, null, null);
        Require(read == 4 && buffer[3] == 4, $"recvfrom: {read}, errno {Marshal.GetLastSystemError()}");
        return $"port {port}, name length {length}";
    }

    private static void WriteLoopback(Span<byte> address, ushort port)
    {
        address.Clear();
        address[0] = SockaddrSize;
        address[1] = AfInet;
        BinaryPrimitives.WriteUInt16BigEndian(address[2..], port);
        address[4] = 127;
        address[7] = 1;
    }
}
