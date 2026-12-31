namespace Village;

// The lines said aloud, and the page kept awake on a phone
public sealed partial class Chat
{
    /// <summary>What says the lines of the room, where the live server has them said.</summary>
    private Speech? _speech;
    /// <summary>What keeps the page awake, on a phone.</summary>
    private Stay? _stay;

    public Speech? Speech => _speech;
    public Stay? Stay => _stay;

    /// <summary>Somebody just wrote in the room, or may have.</summary>
    public void Poke() => _room?.Watch.Poke();

    /// <summary>Says that aloud in the voice of a member, unless one is quiet.</summary>
    public void Voice(string who, string text)
    {
        if (_view.Speech.Offered && !_hush())
        {
            _speech?.Say(who, text);
        }
    }

    private void DrawSpeech()
    {
        HostSpeech said = _view.Speech;
        said.On = _speech != null && _speech.On;
        said.Ready = _speech != null && _speech.Ready;
        said.Saying = _speech != null && _speech.Saying;
        Elements.Mark(_speechButton, "aria-pressed", said.On);
        _speechButton.title = said.On ? "What is written here is read aloud. Click to stop." : "Have what is written here read aloud.";
    }

    /// <summary>Whether the live server has the lines said aloud.</summary>
    public void ReadySpeech(bool offered)
    {
        _view.Speech.Offered = offered;
        if (offered && _speech == null)
        {
            Speech speech = new Speech((who, text) => _company.Live?.Speak(who, text), DrawSpeech);
            _speech = speech;
            Events.Listen(_speechButton, "click", _ => speech.Turn(!speech.On));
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
                Artist = _game.NameOf(_game.MapId),
                Artwork = Rows.Of(new StayPicture { Src = "/branding/village-512.png", Sizes = "512x512", Type = "image/png" }),
            };
            options.Change = DrawStay;
            options.Out = () => _company.Live?.Rest();
            options.Back = () => _company.Live?.Wake();
            _stay = new Stay(options);
        }

        Events.Listen(_stayButton, "click", _ => _stay?.Turn(!_stay.On));
        DrawStay();
        // Shown again: what was said meanwhile, at once
        Screen.WhenSeen(() =>
        {
            if (Screen.IsShown())
            {
                Poke();
            }
        });
    }

    private void DrawStay()
    {
        bool on = _stay != null && _stay.On;
        Elements.Mark(_stayButton, "aria-pressed", on);
        _stayButton.title = on ? "You stay in the village, and hear it, while you use another app. Touch to stop."
            : "Stay in the village, and hear it, while you use another app.";
        _view.Stay = _stay == null ? null : HostView.StayOf(_stay.On, _stay.Awake);
    }
}
