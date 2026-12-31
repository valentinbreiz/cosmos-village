using System.Threading.Tasks;
using Dom = Transpose.Core.dom;

namespace Village;

/// <summary>The video being watched: its line, its card, what plays it there.</summary>
internal sealed class PlayingVideo
{
    public readonly Dom.HTMLElement Item, Card, Box;
    /// <summary>Its line was of a room one has left.</summary>
    public bool Left;
    public PlayingVideo(Dom.HTMLElement item, Dom.HTMLElement card, Dom.HTMLElement box) { Item = item; Card = card; Box = box; }
}

// The videos of the room
public sealed partial class Chat
{
    private PlayingVideo? _playing;

    /// <summary>The video a line links to, under its words: a card to press, for which nothing was asked of YouTube by this page.</summary>
    private sealed class VideoCard
    {
        private readonly Chat _chat;
        private readonly Dom.HTMLElement _item, _card, _still, _name;
        private readonly VideoLink _video;
        private Task<CamePicture?>? _asked;

        public VideoCard(Chat chat, Dom.HTMLElement item, VideoLink video)
        {
            _chat = chat;
            _item = item;
            _video = video;
            Dom.HTMLButtonElement card = Elements.Make<Dom.HTMLButtonElement>("button");
            Dom.HTMLElement still = Elements.Make<Dom.HTMLElement>("span"), name = Elements.Make<Dom.HTMLElement>("span");
            card.type = "button";
            card.className = "village-chat-video";
            still.className = "village-chat-video-still";
            name.className = "village-chat-video-name";
            name.textContent = "YouTube video";
            card.title = "Play it here, from YouTube";
            Elements.AppendBoth(card, still, name);
            _card = card;
            _still = still;
            _name = name;
            Events.Listen(card, "click", _ => _chat.Watch(_item, _card, _video, _name.textContent));
            Elements.Append(item, card);
        }

        /// <summary>Asked once, whoever asks.</summary>
        public Task<CamePicture?> Asked() => _asked ??= Ask();

        /// <summary>What the village's own server knows of it. It has no picture to show above a head.</summary>
        private async Task<CamePicture?> Ask()
        {
            _chat._seen.Unobserve(_item);
            LiveAnswer said = _chat._company.Live != null ? await _chat._company.Live.Video(_video.Id) : new LiveAnswer();
            if (!Elements.IsThere(_item) || (_chat._playing != null && _chat._playing.Item == _item))
            {
                return null;
            }

            // Nothing to play: the link is all there is. Without an answer the
            // card stays as it is, and plays
            if (said.Error == "unknown")
            {
                Elements.Remove(_card);
                return null;
            }

            string title = Account.OneLine(said.Title, 120);
            _name.textContent = title != "" ? title : _name.textContent;
            Dom.Blob? found = Video.StillOf(said.Picture);
            if (found == null)
            {
                return null;
            }

            Dom.HTMLElement image = Elements.Make<Dom.HTMLElement>("img");
            string address = Media.AddressOf(found);
            _chat._pictures.Set(_item, address);
            Media.SetAlt(image, "");
            Media.SetSource(image, address);
            Elements.Append(_still, image);
            return null;
        }
    }

    private void AddVideo(Dom.HTMLElement item, VideoLink video)
    {
        VideoCard card = new VideoCard(this, item, video);
        _waiting.Set(item, card.Asked);
        _seen.Observe(item);
    }

    /// <summary>Plays a video in its line, in place of its card, and stops the one before. It goes on when one walks to another map.</summary>
    private void Watch(Dom.HTMLElement item, Dom.HTMLElement card, VideoLink video, string title)
    {
        StopVideo();
        Dom.HTMLElement box = Elements.Make<Dom.HTMLElement>("div"), bar = Elements.Make<Dom.HTMLElement>("p"), name = Elements.Make<Dom.HTMLElement>("span");
        Dom.HTMLButtonElement close = Elements.Make<Dom.HTMLButtonElement>("button");
        Dom.HTMLElement frame = Elements.Make<Dom.HTMLElement>("iframe");
        box.className = "village-video";
        frame.title = name.textContent = name.title = title;
        close.type = "button";
        close.title = "Close the video";
        close.setAttribute("aria-label", close.title);
        // The cross of a large picture is the same one
        close.className = "village-bare";
        Elements.Append(close, Elements.Copy(Elements.First(".village-picture-close i")));
        Events.Listen(close, "click", _ =>
        {
            StopVideo();
            // The keys stay in the line's box when they are there. From the
            // player, or the map, they go back to walking
            if (Elements.Active() != _chatInput)
            {
                GiveKeysBack();
            }
        });
        Media.Allow(frame, "autoplay; encrypted-media; fullscreen; picture-in-picture");
        // YouTube plays nothing for a site that does not say its name. The
        // player may open a tab, and never move this page
        Media.Referrer(frame, "strict-origin-when-cross-origin");
        Media.Sandbox(frame, "allow-scripts allow-same-origin allow-popups allow-popups-to-escape-sandbox allow-presentation");
        Media.SetSource(frame, Video.PlayerOf(video));
        Elements.AppendBoth(bar, name, close);
        Elements.AppendBoth(box, bar, frame);
        card.hidden = true;
        Elements.Append(item, box);
        Elements.SetData(item, "playing", "");
        Elements.SetData(_panel, "playing", video.Tall ? "tall" : "wide");
        _playing = new PlayingVideo(item, card, box);
    }

    private void StopVideo()
    {
        PlayingVideo? playing = _playing;
        if (playing == null)
        {
            return;
        }

        _playing = null;
        Elements.DropData(_panel, "playing");
        Elements.DropData(playing.Item, "playing");
        Elements.Remove(playing.Box);
        playing.Card.hidden = false;
        if (playing.Left)
        {
            DropLine(playing.Item);
        }

        DrawChat();
    }
}
