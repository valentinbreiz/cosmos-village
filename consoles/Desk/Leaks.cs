using System;
using System.Collections.Generic;
using System.Diagnostics.Tracing;

namespace Village;

/// <summary>What is given to the garbage collector, by type, a sample every hundred kilobytes: `LEAKS=1 Desk bench SITE`.</summary>
internal sealed class Leaks : EventListener
{
    private readonly Dictionary<string, double> _bytes = new Dictionary<string, double>();

    protected override void OnEventSourceCreated(EventSource source)
    {
        if (source.Name == "Microsoft-Windows-DotNETRuntime")
        {
            EnableEvents(source, EventLevel.Verbose, (EventKeywords)1);
        }
    }

    protected override void OnEventWritten(EventWrittenEventArgs one)
    {
        if (one.EventName is not { } name || !name.StartsWith("GCAllocationTick", StringComparison.Ordinal) || one.Payload == null || one.PayloadNames == null)
        {
            return;
        }

        string type = (string)one.Payload[one.PayloadNames.IndexOf("TypeName")]!;
        double bytes = Convert.ToDouble(one.Payload[one.PayloadNames.IndexOf("AllocationAmount64")]);
        lock (_bytes)
        {
            _bytes[type] = _bytes.GetValueOrDefault(type) + bytes;
        }
    }

    public void Tell(int frames)
    {
        lock (_bytes)
        {
            List<KeyValuePair<string, double>> all = new List<KeyValuePair<string, double>>(_bytes);
            all.Sort((a, b) => b.Value.CompareTo(a.Value));
            for (int i = 0; i < Math.Min(14, all.Count); i++)
            {
                Console.WriteLine($"    {all[i].Value / frames,9:F0}  {all[i].Key}");
            }

            _bytes.Clear();
        }
    }
}
