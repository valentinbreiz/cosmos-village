namespace Village;

// The lines said aloud, and the page kept awake on a phone
public sealed partial class Chat
{
    /// <summary>What keeps the page awake, on a phone.</summary>
    private Stay? _stay;

    public Stay? Stay => _stay;

    public void DrawVoice()
    {
        Speech? speech = _chat.Speech;
        HostSpeech said = _view.Speech;
        said.Offered = _chat.IsSaid;
        said.On = speech != null && speech.On;
        said.Ready = speech != null && speech.Ready;
        said.Saying = speech != null && speech.Saying;
        Elements.Mark(_speechButton, "aria-pressed", said.On);
        _speechButton.title = said.On ? "What is written here is read aloud. Click to stop." : "Have what is written here read aloud.";
    }

    private void ListenAloud()
    {
        Events.Listen(_speechButton, "click", _ => _chat.Speech?.Turn(!_chat.Speech.On));
        if (_finger)
        {
            StayOptions options = new StayOptions();
            options.About = () => new StayCard
            {
                Title = "Cosmos village",
                Artist = _chat.PlaceName,
                Artwork = Rows.Of(new StayPicture { Src = "/branding/village-512.png", Sizes = "512x512", Type = "image/png" }),
            };
            options.Change = DrawStay;
            options.Out = () => _chat.Company.Live?.Rest();
            options.Back = () => _chat.Company.Live?.Wake();
            _stay = new Stay(options);
        }

        Events.Listen(_stayButton, "click", _ => _stay?.Turn(!_stay.On));
        DrawStay();
        // Shown again: what was said meanwhile, at once
        Screen.WhenSeen(() =>
        {
            if (Screen.IsShown())
            {
                _chat.Poke();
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
