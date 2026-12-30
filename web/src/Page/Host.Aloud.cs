using Dom = Transpose.Core.dom;

namespace Village;

// The lines said aloud, and the page kept awake on a phone
public sealed partial class Host
{
    /// <summary>What says the lines of the room, where the live server has them said.</summary>
    private Speech? _speech;
    /// <summary>What keeps the page awake, on a phone.</summary>
    private Stay? _stay;

    private void DrawSpeech()
    {
        HostSpeech said = _view.Speech;
        said.On = _speech != null && _speech.On;
        said.Ready = _speech != null && _speech.Ready;
        said.Saying = _speech != null && _speech.Saying;
        _speechButton.setAttribute("aria-pressed", said.On ? "true" : "false");
        _speechButton.title = said.On ? "What is written here is read aloud. Click to stop." : "Have what is written here read aloud.";
    }

    private void ReadySpeech(bool offered)
    {
        _view.Speech.Offered = offered;
        if (offered && _speech == null)
        {
            Speech speech = new Speech((who, text) => _live?.Speak(who, text), DrawSpeech);
            _speech = speech;
            PanelDom.Listen(_speechButton, "click", _ => speech.Turn(!speech.On));
            _global.Speech = speech;
        }

        DrawSpeech();
    }

    private void ReadyStay()
    {
        if (_finger)
        {
            StayOptions options = new StayOptions();
            options.About = () => new StayCard
            {
                Title = "Cosmos village",
                Artist = PlaceName(),
                Artwork = Rows.Of(new StayPicture { Src = "/branding/village-512.png", Sizes = "512x512", Type = "image/png" }),
            };
            options.Change = DrawStay;
            options.Out = () => _live?.Rest();
            options.Back = () => _live?.Wake();
            _stay = new Stay(options);
        }

        PanelDom.Listen(_stayButton, "click", _ => _stay?.Turn(!_stay.On));
        DrawStay();
        // Shown again: what was said meanwhile, at once
        HostPage.WhenSeen(() =>
        {
            if (HostPage.IsShown())
            {
                _room?.Watch.Poke();
            }
        });
    }

    private void DrawStay()
    {
        bool on = _stay != null && _stay.On;
        _stayButton.setAttribute("aria-pressed", on ? "true" : "false");
        _stayButton.title = on ? "You stay in the village, and hear it, while you use another app. Touch to stop."
            : "Stay in the village, and hear it, while you use another app.";
        _view.Stay = _stay == null ? null : HostView.StayOf(_stay.On, _stay.Awake);
    }
}
