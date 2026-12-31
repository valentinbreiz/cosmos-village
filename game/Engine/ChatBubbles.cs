using System;

namespace Village;

public sealed class ChatBubble
{
    public string Text = "";
    public double BornAt;
    public string? MessageId;
}

/// <summary>What was said over whose head, and for how long it shows (engine/VillageChatBubbles.js).</summary>
public static class ChatBubbles
{
    public const double HoldMs = 7000, FadeMs = 1200;
    /// <summary>How many one has over the head at once.</summary>
    public const int StackLimit = 4;

    /// <summary>Adds what somebody said, once: a message may come by two ways, in any order.</summary>
    public static Rows<ChatBubble> Enqueue(Table<string, Rows<ChatBubble>> bubbles, string userId, string text, double now, string? messageId)
    {
        string key = Js.TextOf(userId);
        Rows<ChatBubble> queue = bubbles.Get(key) ?? new Rows<ChatBubble>();
        if (messageId != null && messageId != "" && queue.Any(bubble => bubble.MessageId == messageId))
        {
            return queue;
        }

        ChatBubble said = new ChatBubble();
        said.Text = Js.TextOf(text);
        said.BornAt = now;
        said.MessageId = messageId;
        queue.Add(said);
        if (queue.Count > StackLimit)
        {
            queue.Cut(0, queue.Count - StackLimit);
        }

        bubbles.Set(key, queue);
        return queue;
    }

    /// <summary>How much of a bubble shows, `age` ms after it came.</summary>
    public static double Alpha(double age)
    {
        return age <= HoldMs ? 1 : Math.Max(0, 1 - ((age - HoldMs) / FadeMs));
    }
}
