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
public sealed partial class Host
{
    private PlayingVideo? _playing;

    /// <summary>The video a line links to, under its words: a card to press, for which nothing was asked of YouTube by this page.</summary>
    private sealed class VideoCard
    {
        private readonly Host _host;
        private readonly Dom.HTMLElement _item, _card, _still, _name;
        private readonly VideoLink _video;
        private Task<CamePicture?>? _asked;

        public VideoCard(Host host, Dom.HTMLElement item, VideoLink video)
        {
            _host = host;
            _item = item;
            _video = video;
            Dom.HTMLButtonElement card = PanelDom.Make<Dom.HTMLButtonElement>("button");
            Dom.HTMLElement still = PanelDom.Make<Dom.HTMLElement>("span"), name = PanelDom.Make<Dom.HTMLElement>("span");
            card.type = "button";
            card.className = "village-chat-video";
            still.className = "village-chat-video-still";
            name.className = "village-chat-video-name";
            name.textContent = "YouTube video";
            card.title = "Play it here, from YouTube";
            HostPage.AppendBoth(card, still, name);
            _card = card;
            _still = still;
            _name = name;
            PanelDom.Listen(card, "click", _ => _host.Watch(_item, _card, _video, _name.textContent));
            HostPage.Append(item, card);
        }

        /// <summary>Asked once, whoever asks.</summary>
        public Task<CamePicture?> Asked() => _asked ??= Ask();

        /// <summary>What the village's own server knows of it. It has no picture to show above a head.</summary>
        private async Task<CamePicture?> Ask()
        {
            _host._seen.Unobserve(_item);
            LiveAnswer said = _host._live != null ? await _host._live.Video(_video.Id) : new LiveAnswer();
            if (!HostPage.IsThere(_item) || (_host._playing != null && _host._playing.Item == _item))
            {
                return null;
            }

            // Nothing to play: the link is all there is. Without an answer the
            // card stays as it is, and plays
            if (said.Error == "unknown")
            {
                HostPage.Remove(_card);
                return null;
            }

            string title = Account.OneLine(said.Title, 120);
            _name.textContent = title != "" ? title : _name.textContent;
            Dom.Blob? found = Video.StillOf(said.Picture);
            if (found == null)
            {
                return null;
            }

            Dom.HTMLElement image = PanelDom.Make<Dom.HTMLElement>("img");
            string address = HostPage.AddressOf(found);
            _host._pictures.Set(_item, address);
            HostPage.SetAlt(image, "");
            HostPage.SetSource(image, address);
            HostPage.Append(_still, image);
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
        Dom.HTMLElement box = PanelDom.Make<Dom.HTMLElement>("div"), bar = PanelDom.Make<Dom.HTMLElement>("p"), name = PanelDom.Make<Dom.HTMLElement>("span");
        Dom.HTMLButtonElement close = PanelDom.Make<Dom.HTMLButtonElement>("button");
        Dom.HTMLElement frame = PanelDom.Make<Dom.HTMLElement>("iframe");
        box.className = "village-video";
        frame.title = name.textContent = name.title = title;
        close.type = "button";
        close.title = "Close the video";
        close.setAttribute("aria-label", close.title);
        // The cross of a large picture is the same one
        close.className = "village-bare";
        HostPage.Append(close, HostPage.Copy(HostPage.First(".village-picture-close i")));
        PanelDom.Listen(close, "click", _ =>
        {
            StopVideo();
            // The keys stay in the line's box when they are there. From the
            // player, or the map, they go back to walking
            if (HostPage.Active() != _chatInput)
            {
                GiveKeysBack();
            }
        });
        HostPage.Allow(frame, "autoplay; encrypted-media; fullscreen; picture-in-picture");
        // YouTube plays nothing for a site that does not say its name. The
        // player may open a tab, and never move this page
        HostPage.Referrer(frame, "strict-origin-when-cross-origin");
        HostPage.Sandbox(frame, "allow-scripts allow-same-origin allow-popups allow-popups-to-escape-sandbox allow-presentation");
        HostPage.SetSource(frame, Video.PlayerOf(video));
        HostPage.AppendBoth(bar, name, close);
        HostPage.AppendBoth(box, bar, frame);
        card.hidden = true;
        HostPage.Append(item, box);
        PanelDom.SetData(item, "playing", "");
        PanelDom.SetData(_chat, "playing", video.Tall ? "tall" : "wide");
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
        HostPage.DropData(_chat, "playing");
        HostPage.DropData(playing.Item, "playing");
        HostPage.Remove(playing.Box);
        playing.Card.hidden = false;
        if (playing.Left)
        {
            DropLine(playing.Item);
        }

        DrawChat();
    }
}
