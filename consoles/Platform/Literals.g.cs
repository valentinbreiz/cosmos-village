// Written by make-literals.py from the [ObjectLiteral] classes of ../game. Do not edit.
#nullable enable
using System;

namespace Village;

internal static partial class Plains
{
    static partial void Ready()
    {
        Know<ActSaid>(new ActSaidShape());
        Know<Animal>(new AnimalShape());
        Know<AnimalBook>(new AnimalBookShape());
        Know<AnimalDeed>(new AnimalDeedShape());
        Know<AnimalGround>(new AnimalGroundShape());
        Know<AnimalKind>(new AnimalKindShape());
        Know<AnimalNews>(new AnimalNewsShape());
        Know<AnimalPose>(new AnimalPoseShape());
        Know<AnimalQuestion>(new AnimalQuestionShape());
        Know<BagFeels>(new BagFeelsShape());
        Know<BagPick>(new BagPickShape());
        Know<BagQuestion>(new BagQuestionShape());
        Know<BagSaid>(new BagSaidShape());
        Know<BagState>(new BagStateShape());
        Know<BodyBook>(new BodyBookShape());
        Know<BodySaid>(new BodySaidShape());
        Know<BodyState>(new BodyStateShape());
        Know<Box>(new BoxShape());
        Know<Bubbles.Shown>(new Bubbles_ShownShape());
        Know<Building>(new BuildingShape());
        Know<Character>(new CharacterShape());
        Know<Credit>(new CreditShape());
        Know<FlightSaid>(new FlightSaidShape());
        Know<Forest>(new ForestShape());
        Know<ForestBeyond>(new ForestBeyondShape());
        Know<ForestFloor>(new ForestFloorShape());
        Know<Frames>(new FramesShape());
        Know<FurnishQuestion>(new FurnishQuestionShape());
        Know<Furnishing>(new FurnishingShape());
        Know<Ghosts.Note>(new Ghosts_NoteShape());
        Know<HandlingState>(new HandlingStateShape());
        Know<HouseBook>(new HouseBookShape());
        Know<HouseParcel>(new HouseParcelShape());
        Know<HousePlan>(new HousePlanShape());
        Know<HouseQuestion>(new HouseQuestionShape());
        Know<HttpOptions>(new HttpOptionsShape());
        Know<KeptSession>(new KeptSessionShape());
        Know<Lamp>(new LampShape());
        Know<LandChange>(new LandChangeShape());
        Know<LinePiece>(new LinePieceShape());
        Know<LiveAnswer>(new LiveAnswerShape());
        Know<LiveChoice>(new LiveChoiceShape());
        Know<LiveEvent>(new LiveEventShape());
        Know<LiveHeard>(new LiveHeardShape());
        Know<LiveIndoors>(new LiveIndoorsShape());
        Know<LiveInfo>(new LiveInfoShape());
        Know<LivePerson>(new LivePersonShape());
        Know<LivePlace>(new LivePlaceShape());
        Know<LiveRoom>(new LiveRoomShape());
        Know<LiveSent>(new LiveSentShape());
        Know<LiveStep>(new LiveStepShape());
        Know<Map>(new MapShape());
        Know<MatrixBody>(new MatrixBodyShape());
        Know<MeetingState>(new MeetingStateShape());
        Know<Outfit>(new OutfitShape());
        Know<PaintBox>(new PaintBoxShape());
        Know<PaintGround>(new PaintGroundShape());
        Know<PaintQuestion>(new PaintQuestionShape());
        Know<PaintTile>(new PaintTileShape());
        Know<PictureInfo>(new PictureInfoShape());
        Know<Piece>(new PieceShape());
        Know<PieceAct>(new PieceActShape());
        Know<PieceShown>(new PieceShownShape());
        Know<Plot>(new PlotShape());
        Know<Portal>(new PortalShape());
        Know<Presence>(new PresenceShape());
        Know<RoomContent>(new RoomContentShape());
        Know<RoomEvent>(new RoomEventShape());
        Know<RoomFilter>(new RoomFilterShape());
        Know<Scene>(new SceneShape());
        Know<SeatPlan>(new SeatPlanShape());
        Know<SeatTaken>(new SeatTakenShape());
        Know<SignInName>(new SignInNameShape());
        Know<SignInQuestion>(new SignInQuestionShape());
        Know<Skill>(new SkillShape());
        Know<SkyTrial>(new SkyTrialShape());
        Know<Speech.Tally>(new Speech_TallyShape());
        Know<Spot>(new SpotShape());
        Know<Sway>(new SwayShape());
        Know<Tended>(new TendedShape());
        Know<Terrain>(new TerrainShape());
        Know<TextLink>(new TextLinkShape());
        Know<Thing>(new ThingShape());
        Know<ThingBook>(new ThingBookShape());
        Know<ThingUse>(new ThingUseShape());
        Know<TileDefinition>(new TileDefinitionShape());
        Know<TilesetFile>(new TilesetFileShape());
        Know<ToldBy>(new ToldByShape());
        Know<ToldChanges>(new ToldChangesShape());
        Know<ToldDeed>(new ToldDeedShape());
        Know<ToldLevel>(new ToldLevelShape());
        Know<ToldThings>(new ToldThingsShape());
        Know<WallSet>(new WallSetShape());
        KnowRows<Animal>();
        KnowRows<Box>();
        KnowRows<Building>();
        KnowRows<Character>();
        KnowRows<Credit>();
        KnowRows<Furnishing>();
        KnowRows<LinePiece>();
        KnowRows<LiveChoice>();
        KnowRows<LiveHeard>();
        KnowRows<LiveIndoors>();
        KnowRows<LivePerson>();
        KnowRows<LiveStep>();
        KnowRows<Map>();
        KnowRows<PaintGround>();
        KnowRows<PaintTile>();
        KnowRows<Piece>();
        KnowRows<Plot>();
        KnowRows<Portal>();
        KnowRows<Presence>();
        KnowRows<Rows<Box>>();
        KnowRows<Rows<Rows<Box>>>();
        KnowRows<Rows<Rows<double>>>();
        KnowRows<Rows<Rows<object>>>();
        KnowRows<Rows<Rows<string>>>();
        KnowRows<Rows<double>>();
        KnowRows<Rows<int>>();
        KnowRows<Rows<object>>();
        KnowRows<Rows<string>>();
        KnowRows<Skill>();
        KnowRows<Spot>();
        KnowRows<Terrain>();
        KnowRows<TextLink>();
        KnowRows<Thing>();
        KnowRows<TileDefinition>();
        KnowRows<WallSet>();
        KnowRows<bool>();
        KnowRows<double>();
        KnowRows<int>();
        KnowRows<object>();
        KnowRows<string>();
    }

    private sealed class ActSaidShape : Shape
    {
        private static readonly string[] s_names = { "id", "do", "key", "map", "x", "y", "f", "to", "got", "piece" };
        public override string[] Names => s_names;
        public override object New() => new ActSaid();

        public override object? Get(object item, string key)
        {
            ActSaid one = (ActSaid)item;
            switch (key)
            {
                case "id": return one.Id;
                case "do": return one.Do;
                case "key": return one.Key;
                case "map": return one.Map;
                case "x": return one.X;
                case "y": return one.Y;
                case "f": return one.F;
                case "to": return one.To;
                case "got": return one.Got;
                case "piece": return one.Piece;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            ActSaid one = (ActSaid)item;
            switch (key)
            {
                case "id": one.Id = Js.As<string>(value); return true;
                case "do": one.Do = Js.As<string>(value); return true;
                case "key": one.Key = Js.As<string>(value); return true;
                case "map": one.Map = Js.As<string>(value); return true;
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "f": one.F = Js.As<double?>(value); return true;
                case "to": one.To = Js.As<Rows<Rows<double>>>(value); return true;
                case "got": one.Got = Js.As<object>(value); return true;
                case "piece": one.Piece = Js.As<Box>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            ActSaid one = (ActSaid)item;
            return new ActSaid { Id = one.Id, Do = one.Do, Key = one.Key, Map = one.Map, X = one.X, Y = one.Y, F = one.F, To = one.To, Got = one.Got, Piece = one.Piece };
        }
    }

    private sealed class AnimalShape : Shape
    {
        private static readonly string[] s_names = { "id", "kind", "look", "map", "spots", "home", "seed", "turns" };
        public override string[] Names => s_names;
        public override object New() => new Animal();

        public override object? Get(object item, string key)
        {
            Animal one = (Animal)item;
            switch (key)
            {
                case "id": return one.Id;
                case "kind": return one.Kind;
                case "look": return one.Look;
                case "map": return one.Map;
                case "spots": return one.Spots;
                case "home": return one.Home;
                case "seed": return one.Seed;
                case "turns": return one.Turns;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Animal one = (Animal)item;
            switch (key)
            {
                case "id": one.Id = Js.As<string>(value); return true;
                case "kind": one.Kind = Js.As<string>(value); return true;
                case "look": one.Look = Js.As<string>(value); return true;
                case "map": one.Map = Js.As<string>(value); return true;
                case "spots": one.Spots = Js.As<Rows<Rows<double>>>(value); return true;
                case "home": one.Home = Js.As<Rows<double>>(value); return true;
                case "seed": one.Seed = Js.As<double>(value); return true;
                case "turns": one.Turns = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Animal one = (Animal)item;
            return new Animal { Id = one.Id, Kind = one.Kind, Look = one.Look, Map = one.Map, Spots = one.Spots, Home = one.Home, Seed = one.Seed, Turns = one.Turns };
        }
    }

    private sealed class AnimalBookShape : Shape
    {
        private static readonly string[] s_names = { "tile", "kinds", "poses", "animals" };
        public override string[] Names => s_names;
        public override object New() => new AnimalBook();

        public override object? Get(object item, string key)
        {
            AnimalBook one = (AnimalBook)item;
            switch (key)
            {
                case "tile": return one.Tile;
                case "kinds": return one.Kinds;
                case "poses": return one.Poses;
                case "animals": return one.Animals;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            AnimalBook one = (AnimalBook)item;
            switch (key)
            {
                case "tile": one.Tile = Js.As<double>(value); return true;
                case "kinds": one.Kinds = Js.As<object>(value); return true;
                case "poses": one.Poses = Js.As<object>(value); return true;
                case "animals": one.Animals = Js.As<Rows<object>>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            AnimalBook one = (AnimalBook)item;
            return new AnimalBook { Tile = one.Tile, Kinds = one.Kinds, Poses = one.Poses, Animals = one.Animals };
        }
    }

    private sealed class AnimalDeedShape : Shape
    {
        private static readonly string[] s_names = { "label", "asleep" };
        public override string[] Names => s_names;
        public override object New() => new AnimalDeed();

        public override object? Get(object item, string key)
        {
            AnimalDeed one = (AnimalDeed)item;
            switch (key)
            {
                case "label": return one.Label;
                case "asleep": return one.Asleep;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            AnimalDeed one = (AnimalDeed)item;
            switch (key)
            {
                case "label": one.Label = Js.As<string>(value); return true;
                case "asleep": one.Asleep = Js.As<bool>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            AnimalDeed one = (AnimalDeed)item;
            return new AnimalDeed { Label = one.Label, Asleep = one.Asleep };
        }
    }

    private sealed class AnimalGroundShape : Shape
    {
        private static readonly string[] s_names = { "x", "y", "width", "height", "id" };
        public override string[] Names => s_names;
        public override object New() => new AnimalGround();

        public override object? Get(object item, string key)
        {
            AnimalGround one = (AnimalGround)item;
            switch (key)
            {
                case "x": return one.X;
                case "y": return one.Y;
                case "width": return one.Width;
                case "height": return one.Height;
                case "id": return one.Id;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            AnimalGround one = (AnimalGround)item;
            switch (key)
            {
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "width": one.Width = Js.As<double>(value); return true;
                case "height": one.Height = Js.As<double>(value); return true;
                case "id": one.Id = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            AnimalGround one = (AnimalGround)item;
            return new AnimalGround { X = one.X, Y = one.Y, Width = one.Width, Height = one.Height, Id = one.Id };
        }
    }

    private sealed class AnimalKindShape : Shape
    {
        private static readonly string[] s_names = { "name", "poses", "ways", "on", "finds", "line", "speed", "dash", "lift", "hop", "slot", "roams", "hours", "rain", "unseen", "shy", "trust", "stays", "likes", "hungry", "comes", "tempted", "lands", "steals", "reach", "deeds", "words" };
        public override string[] Names => s_names;
        public override object New() => new AnimalKind();

        public override object? Get(object item, string key)
        {
            AnimalKind one = (AnimalKind)item;
            switch (key)
            {
                case "name": return one.Name;
                case "poses": return one.Poses;
                case "ways": return one.Ways;
                case "on": return one.On;
                case "finds": return one.Finds;
                case "line": return one.Line;
                case "speed": return one.Speed;
                case "dash": return one.Dash;
                case "lift": return one.Lift;
                case "hop": return one.Hop;
                case "slot": return one.Slot;
                case "roams": return one.Roams;
                case "hours": return one.Hours;
                case "rain": return one.Rain;
                case "unseen": return one.Unseen;
                case "shy": return one.Shy;
                case "trust": return one.Trust;
                case "stays": return one.Stays;
                case "likes": return one.Likes;
                case "hungry": return one.Hungry;
                case "comes": return one.Comes;
                case "tempted": return one.Tempted;
                case "lands": return one.Lands;
                case "steals": return one.Steals;
                case "reach": return one.Reach;
                case "deeds": return one.Deeds;
                case "words": return one.Words;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            AnimalKind one = (AnimalKind)item;
            switch (key)
            {
                case "name": one.Name = Js.As<string>(value); return true;
                case "poses": one.Poses = Js.As<object>(value); return true;
                case "ways": one.Ways = Js.As<Rows<string>>(value); return true;
                case "on": one.On = Js.As<string>(value); return true;
                case "finds": one.Finds = Js.As<bool>(value); return true;
                case "line": one.Line = Js.As<bool>(value); return true;
                case "speed": one.Speed = Js.As<double>(value); return true;
                case "dash": one.Dash = Js.As<double>(value); return true;
                case "lift": one.Lift = Js.As<double>(value); return true;
                case "hop": one.Hop = Js.As<double>(value); return true;
                case "slot": one.Slot = Js.As<double>(value); return true;
                case "roams": one.Roams = Js.As<double>(value); return true;
                case "hours": one.Hours = Js.As<Rows<double>>(value); return true;
                case "rain": one.Rain = Js.As<string>(value); return true;
                case "unseen": one.Unseen = Js.As<Rows<string>>(value); return true;
                case "shy": one.Shy = Js.As<double>(value); return true;
                case "trust": one.Trust = Js.As<double>(value); return true;
                case "stays": one.Stays = Js.As<Rows<double>>(value); return true;
                case "likes": one.Likes = Js.As<Rows<string>>(value); return true;
                case "hungry": one.Hungry = Js.As<double>(value); return true;
                case "comes": one.Comes = Js.As<double>(value); return true;
                case "tempted": one.Tempted = Js.As<bool>(value); return true;
                case "lands": one.Lands = Js.As<bool>(value); return true;
                case "steals": one.Steals = Js.As<double>(value); return true;
                case "reach": one.Reach = Js.As<double>(value); return true;
                case "deeds": one.Deeds = Js.As<object>(value); return true;
                case "words": one.Words = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            AnimalKind one = (AnimalKind)item;
            return new AnimalKind { Name = one.Name, Poses = one.Poses, Ways = one.Ways, On = one.On, Finds = one.Finds, Line = one.Line, Speed = one.Speed, Dash = one.Dash, Lift = one.Lift, Hop = one.Hop, Slot = one.Slot, Roams = one.Roams, Hours = one.Hours, Rain = one.Rain, Unseen = one.Unseen, Shy = one.Shy, Trust = one.Trust, Stays = one.Stays, Likes = one.Likes, Hungry = one.Hungry, Comes = one.Comes, Tempted = one.Tempted, Lands = one.Lands, Steals = one.Steals, Reach = one.Reach, Deeds = one.Deeds, Words = one.Words };
        }
    }

    private sealed class AnimalNewsShape : Shape
    {
        private static readonly string[] s_names = { "now", "map", "acts", "fed", "mine" };
        public override string[] Names => s_names;
        public override object New() => new AnimalNews();

        public override object? Get(object item, string key)
        {
            AnimalNews one = (AnimalNews)item;
            switch (key)
            {
                case "now": return one.Now;
                case "map": return one.Map;
                case "acts": return one.Acts;
                case "fed": return one.Fed;
                case "mine": return one.Mine;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            AnimalNews one = (AnimalNews)item;
            switch (key)
            {
                case "now": one.Now = Js.As<double?>(value); return true;
                case "map": one.Map = Js.As<string>(value); return true;
                case "acts": one.Acts = Js.As<object>(value); return true;
                case "fed": one.Fed = Js.As<object>(value); return true;
                case "mine": one.Mine = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            AnimalNews one = (AnimalNews)item;
            return new AnimalNews { Now = one.Now, Map = one.Map, Acts = one.Acts, Fed = one.Fed, Mine = one.Mine };
        }
    }

    private sealed class AnimalPoseShape : Shape
    {
        private static readonly string[] s_names = { "at", "size", "box", "count", "ms", "inks", "frames", "strokes" };
        public override string[] Names => s_names;
        public override object New() => new AnimalPose();

        public override object? Get(object item, string key)
        {
            AnimalPose one = (AnimalPose)item;
            switch (key)
            {
                case "at": return one.At;
                case "size": return one.Size;
                case "box": return one.Box;
                case "count": return one.Count;
                case "ms": return one.Ms;
                case "inks": return one.Inks;
                case "frames": return one.Frames;
                case "strokes": return one.Strokes;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            AnimalPose one = (AnimalPose)item;
            switch (key)
            {
                case "at": one.At = Js.As<Rows<double>>(value); return true;
                case "size": one.Size = Js.As<Rows<double>>(value); return true;
                case "box": one.Box = Js.As<Rows<double>>(value); return true;
                case "count": one.Count = Js.As<double>(value); return true;
                case "ms": one.Ms = Js.As<double>(value); return true;
                case "inks": one.Inks = Js.As<object>(value); return true;
                case "frames": one.Frames = Js.As<Rows<Rows<string>>>(value); return true;
                case "strokes": one.Strokes = Js.As<Rows<Rows<Dab>>>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            AnimalPose one = (AnimalPose)item;
            return new AnimalPose { At = one.At, Size = one.Size, Box = one.Box, Count = one.Count, Ms = one.Ms, Inks = one.Inks, Frames = one.Frames, Strokes = one.Strokes };
        }
    }

    private sealed class AnimalQuestionShape : Shape
    {
        private static readonly string[] s_names = { "map", "id", "do" };
        public override string[] Names => s_names;
        public override object New() => new AnimalQuestion();

        public override object? Get(object item, string key)
        {
            AnimalQuestion one = (AnimalQuestion)item;
            switch (key)
            {
                case "map": return one.Map;
                case "id": return one.Id;
                case "do": return one.Do;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            AnimalQuestion one = (AnimalQuestion)item;
            switch (key)
            {
                case "map": one.Map = Js.As<string>(value); return true;
                case "id": one.Id = Js.As<string>(value); return true;
                case "do": one.Do = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            AnimalQuestion one = (AnimalQuestion)item;
            return new AnimalQuestion { Map = one.Map, Id = one.Id, Do = one.Do };
        }
    }

    private sealed class BagFeelsShape : Shape
    {
        private static readonly string[] s_names = { "fast", "small" };
        public override string[] Names => s_names;
        public override object New() => new BagFeels();

        public override object? Get(object item, string key)
        {
            BagFeels one = (BagFeels)item;
            switch (key)
            {
                case "fast": return one.Fast;
                case "small": return one.Small;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            BagFeels one = (BagFeels)item;
            switch (key)
            {
                case "fast": one.Fast = Js.As<double?>(value); return true;
                case "small": one.Small = Js.As<double?>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            BagFeels one = (BagFeels)item;
            return new BagFeels { Fast = one.Fast, Small = one.Small };
        }
    }

    private sealed class BagPickShape : Shape
    {
        private static readonly string[] s_names = { "key", "slot" };
        public override string[] Names => s_names;
        public override object New() => new BagPick();

        public override object? Get(object item, string key)
        {
            BagPick one = (BagPick)item;
            switch (key)
            {
                case "key": return one.Key;
                case "slot": return one.Slot;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            BagPick one = (BagPick)item;
            switch (key)
            {
                case "key": one.Key = Js.As<string>(value); return true;
                case "slot": one.Slot = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            BagPick one = (BagPick)item;
            return new BagPick { Key = one.Key, Slot = one.Slot };
        }
    }

    private sealed class BagQuestionShape : Shape
    {
        private static readonly string[] s_names = { "map", "do", "slot", "key", "many", "id" };
        public override string[] Names => s_names;
        public override object New() => new BagQuestion();

        public override object? Get(object item, string key)
        {
            BagQuestion one = (BagQuestion)item;
            switch (key)
            {
                case "map": return one.Map;
                case "do": return one.Do;
                case "slot": return one.Slot;
                case "key": return one.Key;
                case "many": return one.Many;
                case "id": return one.Id;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            BagQuestion one = (BagQuestion)item;
            switch (key)
            {
                case "map": one.Map = Js.As<string>(value); return true;
                case "do": one.Do = Js.As<string>(value); return true;
                case "slot": one.Slot = Js.As<string>(value); return true;
                case "key": one.Key = Js.As<string>(value); return true;
                case "many": one.Many = Js.As<double?>(value); return true;
                case "id": one.Id = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            BagQuestion one = (BagQuestion)item;
            return new BagQuestion { Map = one.Map, Do = one.Do, Slot = one.Slot, Key = one.Key, Many = one.Many, Id = one.Id };
        }
    }

    private sealed class BagSaidShape : Shape
    {
        private static readonly string[] s_names = { "bag", "on", "feels" };
        public override string[] Names => s_names;
        public override object New() => new BagSaid();

        public override object? Get(object item, string key)
        {
            BagSaid one = (BagSaid)item;
            switch (key)
            {
                case "bag": return one.Bag;
                case "on": return one.On;
                case "feels": return one.Feels;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            BagSaid one = (BagSaid)item;
            switch (key)
            {
                case "bag": one.Bag = Js.As<object>(value); return true;
                case "on": one.On = Js.As<object>(value); return true;
                case "feels": one.Feels = Js.As<BagFeels>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            BagSaid one = (BagSaid)item;
            return new BagSaid { Bag = one.Bag, On = one.On, Feels = one.Feels };
        }
    }

    private sealed class BagStateShape : Shape
    {
        private static readonly string[] s_names = { "offered", "open", "bag", "on", "chosen", "note", "deed", "feels", "busy" };
        public override string[] Names => s_names;
        public override object New() => new BagState();

        public override object? Get(object item, string key)
        {
            BagState one = (BagState)item;
            switch (key)
            {
                case "offered": return one.Offered;
                case "open": return one.Open;
                case "bag": return one.Bag;
                case "on": return one.On;
                case "chosen": return one.Chosen;
                case "note": return one.Note;
                case "deed": return one.Deed;
                case "feels": return one.Feels;
                case "busy": return one.Busy;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            BagState one = (BagState)item;
            switch (key)
            {
                case "offered": one.Offered = Js.As<bool>(value); return true;
                case "open": one.Open = Js.As<bool>(value); return true;
                case "bag": one.Bag = Js.As<object>(value); return true;
                case "on": one.On = Js.As<Outfit>(value); return true;
                case "chosen": one.Chosen = Js.As<BagPick>(value); return true;
                case "note": one.Note = Js.As<string>(value); return true;
                case "deed": one.Deed = Js.As<string>(value); return true;
                case "feels": one.Feels = Js.As<string>(value); return true;
                case "busy": one.Busy = Js.As<bool>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            BagState one = (BagState)item;
            return new BagState { Offered = one.Offered, Open = one.Open, Bag = one.Bag, On = one.On, Chosen = one.Chosen, Note = one.Note, Deed = one.Deed, Feels = one.Feels, Busy = one.Busy };
        }
    }

    private sealed class BodyBookShape : Shape
    {
        private static readonly string[] s_names = { "full", "hearts", "mends", "steps", "skills" };
        public override string[] Names => s_names;
        public override object New() => new BodyBook();

        public override object? Get(object item, string key)
        {
            BodyBook one = (BodyBook)item;
            switch (key)
            {
                case "full": return one.Full;
                case "hearts": return one.Hearts;
                case "mends": return one.Mends;
                case "steps": return one.Steps;
                case "skills": return one.Skills;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            BodyBook one = (BodyBook)item;
            switch (key)
            {
                case "full": one.Full = Js.As<double>(value); return true;
                case "hearts": one.Hearts = Js.As<double>(value); return true;
                case "mends": one.Mends = Js.As<double>(value); return true;
                case "steps": one.Steps = Js.As<Rows<double>>(value); return true;
                case "skills": one.Skills = Js.As<Rows<Skill>>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            BodyBook one = (BodyBook)item;
            return new BodyBook { Full = one.Full, Hearts = one.Hearts, Mends = one.Mends, Steps = one.Steps, Skills = one.Skills };
        }
    }

    private sealed class BodySaidShape : Shape
    {
        private static readonly string[] s_names = { "food", "hearts", "done" };
        public override string[] Names => s_names;
        public override object New() => new BodySaid();

        public override object? Get(object item, string key)
        {
            BodySaid one = (BodySaid)item;
            switch (key)
            {
                case "food": return one.Food;
                case "hearts": return one.Hearts;
                case "done": return one.Done;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            BodySaid one = (BodySaid)item;
            switch (key)
            {
                case "food": one.Food = Js.As<object>(value); return true;
                case "hearts": one.Hearts = Js.As<object>(value); return true;
                case "done": one.Done = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            BodySaid one = (BodySaid)item;
            return new BodySaid { Food = one.Food, Hearts = one.Hearts, Done = one.Done };
        }
    }

    private sealed class BodyStateShape : Shape
    {
        private static readonly string[] s_names = { "offered", "open", "food", "hearts", "done", "level" };
        public override string[] Names => s_names;
        public override object New() => new BodyState();

        public override object? Get(object item, string key)
        {
            BodyState one = (BodyState)item;
            switch (key)
            {
                case "offered": return one.Offered;
                case "open": return one.Open;
                case "food": return one.Food;
                case "hearts": return one.Hearts;
                case "done": return one.Done;
                case "level": return one.Level;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            BodyState one = (BodyState)item;
            switch (key)
            {
                case "offered": one.Offered = Js.As<bool>(value); return true;
                case "open": one.Open = Js.As<bool>(value); return true;
                case "food": one.Food = Js.As<double?>(value); return true;
                case "hearts": one.Hearts = Js.As<double?>(value); return true;
                case "done": one.Done = Js.As<object>(value); return true;
                case "level": one.Level = Js.As<double?>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            BodyState one = (BodyState)item;
            return new BodyState { Offered = one.Offered, Open = one.Open, Food = one.Food, Hearts = one.Hearts, Done = one.Done, Level = one.Level };
        }
    }

    private sealed class BoxShape : Shape
    {
        private static readonly string[] s_names = { "x", "y", "width", "height" };
        public override string[] Names => s_names;
        public override object New() => new Box();

        public override object? Get(object item, string key)
        {
            Box one = (Box)item;
            switch (key)
            {
                case "x": return one.X;
                case "y": return one.Y;
                case "width": return one.Width;
                case "height": return one.Height;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Box one = (Box)item;
            switch (key)
            {
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "width": one.Width = Js.As<double>(value); return true;
                case "height": one.Height = Js.As<double>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Box one = (Box)item;
            return new Box { X = one.X, Y = one.Y, Width = one.Width, Height = one.Height };
        }
    }

    private sealed class Bubbles_ShownShape : Shape
    {
        private static readonly string[] s_names = { "naturalWidth", "naturalHeight", "place", "picture" };
        public override string[] Names => s_names;
        public override object New() => new Bubbles.Shown();

        public override object? Get(object item, string key)
        {
            Bubbles.Shown one = (Bubbles.Shown)item;
            switch (key)
            {
                case "naturalWidth": return one.NaturalWidth;
                case "naturalHeight": return one.NaturalHeight;
                case "place": return one.Place;
                case "picture": return one.Picture;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Bubbles.Shown one = (Bubbles.Shown)item;
            switch (key)
            {
                case "naturalWidth": one.NaturalWidth = Js.As<double>(value); return true;
                case "naturalHeight": one.NaturalHeight = Js.As<double>(value); return true;
                case "place": one.Place = Js.As<Action<double, double, double, double>>(value); return true;
                case "picture": one.Picture = Js.As<Picture>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Bubbles.Shown one = (Bubbles.Shown)item;
            return new Bubbles.Shown { NaturalWidth = one.NaturalWidth, NaturalHeight = one.NaturalHeight, Place = one.Place, Picture = one.Picture };
        }
    }

    private sealed class BuildingShape : Shape
    {
        private static readonly string[] s_names = { "x", "y", "width", "height", "id", "name", "frontY", "color", "roofColor", "hint", "spriteKey", "interiorMapId", "entranceTile", "entranceTiles", "collisionRects", "plotId" };
        public override string[] Names => s_names;
        public override object New() => new Building();

        public override object? Get(object item, string key)
        {
            Building one = (Building)item;
            switch (key)
            {
                case "x": return one.X;
                case "y": return one.Y;
                case "width": return one.Width;
                case "height": return one.Height;
                case "id": return one.Id;
                case "name": return one.Name;
                case "frontY": return one.FrontY;
                case "color": return one.Color;
                case "roofColor": return one.RoofColor;
                case "hint": return one.Hint;
                case "spriteKey": return one.SpriteKey;
                case "interiorMapId": return one.InteriorMapId;
                case "entranceTile": return one.EntranceTile;
                case "entranceTiles": return one.EntranceTiles;
                case "collisionRects": return one.CollisionRects;
                case "plotId": return one.PlotId;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Building one = (Building)item;
            switch (key)
            {
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "width": one.Width = Js.As<double>(value); return true;
                case "height": one.Height = Js.As<double>(value); return true;
                case "id": one.Id = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "frontY": one.FrontY = Js.As<double?>(value); return true;
                case "color": one.Color = Js.As<string>(value); return true;
                case "roofColor": one.RoofColor = Js.As<string>(value); return true;
                case "hint": one.Hint = Js.As<string>(value); return true;
                case "spriteKey": one.SpriteKey = Js.As<string>(value); return true;
                case "interiorMapId": one.InteriorMapId = Js.As<string>(value); return true;
                case "entranceTile": one.EntranceTile = Js.As<Spot>(value); return true;
                case "entranceTiles": one.EntranceTiles = Js.As<Rows<Spot>>(value); return true;
                case "collisionRects": one.CollisionRects = Js.As<Rows<Box>>(value); return true;
                case "plotId": one.PlotId = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Building one = (Building)item;
            return new Building { X = one.X, Y = one.Y, Width = one.Width, Height = one.Height, Id = one.Id, Name = one.Name, FrontY = one.FrontY, Color = one.Color, RoofColor = one.RoofColor, Hint = one.Hint, SpriteKey = one.SpriteKey, InteriorMapId = one.InteriorMapId, EntranceTile = one.EntranceTile, EntranceTiles = one.EntranceTiles, CollisionRects = one.CollisionRects, PlotId = one.PlotId };
        }
    }

    private sealed class CharacterShape : Shape
    {
        private static readonly string[] s_names = { "userId", "name", "mapId", "x", "y", "isLocalPlayer", "avatarUrl", "accentColor" };
        public override string[] Names => s_names;
        public override object New() => new Character();

        public override object? Get(object item, string key)
        {
            Character one = (Character)item;
            switch (key)
            {
                case "userId": return one.UserId;
                case "name": return one.Name;
                case "mapId": return one.MapId;
                case "x": return one.X;
                case "y": return one.Y;
                case "isLocalPlayer": return one.IsLocalPlayer;
                case "avatarUrl": return one.AvatarUrl;
                case "accentColor": return one.AccentColor;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Character one = (Character)item;
            switch (key)
            {
                case "userId": one.UserId = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "mapId": one.MapId = Js.As<string>(value); return true;
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "isLocalPlayer": one.IsLocalPlayer = Js.As<bool>(value); return true;
                case "avatarUrl": one.AvatarUrl = Js.As<string>(value); return true;
                case "accentColor": one.AccentColor = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Character one = (Character)item;
            return new Character { UserId = one.UserId, Name = one.Name, MapId = one.MapId, X = one.X, Y = one.Y, IsLocalPlayer = one.IsLocalPlayer, AvatarUrl = one.AvatarUrl, AccentColor = one.AccentColor };
        }
    }

    private sealed class CreditShape : Shape
    {
        private static readonly string[] s_names = { "name", "author", "url" };
        public override string[] Names => s_names;
        public override object New() => new Credit();

        public override object? Get(object item, string key)
        {
            Credit one = (Credit)item;
            switch (key)
            {
                case "name": return one.Name;
                case "author": return one.Author;
                case "url": return one.Url;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Credit one = (Credit)item;
            switch (key)
            {
                case "name": one.Name = Js.As<string>(value); return true;
                case "author": one.Author = Js.As<string>(value); return true;
                case "url": one.Url = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Credit one = (Credit)item;
            return new Credit { Name = one.Name, Author = one.Author, Url = one.Url };
        }
    }

    private sealed class FlightSaidShape : Shape
    {
        private static readonly string[] s_names = { "map", "id", "key", "from", "to", "ms", "high" };
        public override string[] Names => s_names;
        public override object New() => new FlightSaid();

        public override object? Get(object item, string key)
        {
            FlightSaid one = (FlightSaid)item;
            switch (key)
            {
                case "map": return one.Map;
                case "id": return one.Id;
                case "key": return one.Key;
                case "from": return one.From;
                case "to": return one.To;
                case "ms": return one.Ms;
                case "high": return one.High;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            FlightSaid one = (FlightSaid)item;
            switch (key)
            {
                case "map": one.Map = Js.As<string>(value); return true;
                case "id": one.Id = Js.As<string>(value); return true;
                case "key": one.Key = Js.As<string>(value); return true;
                case "from": one.From = Js.As<Rows<double>>(value); return true;
                case "to": one.To = Js.As<Rows<double>>(value); return true;
                case "ms": one.Ms = Js.As<double>(value); return true;
                case "high": one.High = Js.As<double?>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            FlightSaid one = (FlightSaid)item;
            return new FlightSaid { Map = one.Map, Id = one.Id, Key = one.Key, From = one.From, To = one.To, Ms = one.Ms, High = one.High };
        }
    }

    private sealed class ForestShape : Shape
    {
        private static readonly string[] s_names = { "shut", "floor", "standing", "beyond", "sizes" };
        public override string[] Names => s_names;
        public override object New() => new Forest();

        public override object? Get(object item, string key)
        {
            Forest one = (Forest)item;
            switch (key)
            {
                case "shut": return one.Shut;
                case "floor": return one.Floor;
                case "standing": return one.Standing;
                case "beyond": return one.Beyond;
                case "sizes": return one.Sizes;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Forest one = (Forest)item;
            switch (key)
            {
                case "shut": one.Shut = Js.As<Rows<Rows<double>>>(value); return true;
                case "floor": one.Floor = Js.As<ForestFloor>(value); return true;
                case "standing": one.Standing = Js.As<Rows<Rows<object>>>(value); return true;
                case "beyond": one.Beyond = Js.As<ForestBeyond>(value); return true;
                case "sizes": one.Sizes = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Forest one = (Forest)item;
            return new Forest { Shut = one.Shut, Floor = one.Floor, Standing = one.Standing, Beyond = one.Beyond, Sizes = one.Sizes };
        }
    }

    private sealed class ForestBeyondShape : Shape
    {
        private static readonly string[] s_names = { "from", "size", "trees" };
        public override string[] Names => s_names;
        public override object New() => new ForestBeyond();

        public override object? Get(object item, string key)
        {
            ForestBeyond one = (ForestBeyond)item;
            switch (key)
            {
                case "from": return one.From;
                case "size": return one.Size;
                case "trees": return one.Trees;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            ForestBeyond one = (ForestBeyond)item;
            switch (key)
            {
                case "from": one.From = Js.As<Rows<double>>(value); return true;
                case "size": one.Size = Js.As<Rows<double>>(value); return true;
                case "trees": one.Trees = Js.As<Rows<Rows<object>>>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            ForestBeyond one = (ForestBeyond)item;
            return new ForestBeyond { From = one.From, Size = one.Size, Trees = one.Trees };
        }
    }

    private sealed class ForestFloorShape : Shape
    {
        private static readonly string[] s_names = { "keys", "layers" };
        public override string[] Names => s_names;
        public override object New() => new ForestFloor();

        public override object? Get(object item, string key)
        {
            ForestFloor one = (ForestFloor)item;
            switch (key)
            {
                case "keys": return one.Keys;
                case "layers": return one.Layers;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            ForestFloor one = (ForestFloor)item;
            switch (key)
            {
                case "keys": one.Keys = Js.As<object>(value); return true;
                case "layers": one.Layers = Js.As<Rows<Rows<string>>>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            ForestFloor one = (ForestFloor)item;
            return new ForestFloor { Keys = one.Keys, Layers = one.Layers };
        }
    }

    private sealed class FramesShape : Shape
    {
        private static readonly string[] s_names = { "x", "y", "count", "step", "ms" };
        public override string[] Names => s_names;
        public override object New() => new Frames();

        public override object? Get(object item, string key)
        {
            Frames one = (Frames)item;
            switch (key)
            {
                case "x": return one.X;
                case "y": return one.Y;
                case "count": return one.Count;
                case "step": return one.Step;
                case "ms": return one.Ms;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Frames one = (Frames)item;
            switch (key)
            {
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "count": one.Count = Js.As<double>(value); return true;
                case "step": one.Step = Js.As<double>(value); return true;
                case "ms": one.Ms = Js.As<double>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Frames one = (Frames)item;
            return new Frames { X = one.X, Y = one.Y, Count = one.Count, Step = one.Step, Ms = one.Ms };
        }
    }

    private sealed class FurnishQuestionShape : Shape
    {
        private static readonly string[] s_names = { "map", "do", "id", "key", "x", "y" };
        public override string[] Names => s_names;
        public override object New() => new FurnishQuestion();

        public override object? Get(object item, string key)
        {
            FurnishQuestion one = (FurnishQuestion)item;
            switch (key)
            {
                case "map": return one.Map;
                case "do": return one.Do;
                case "id": return one.Id;
                case "key": return one.Key;
                case "x": return one.X;
                case "y": return one.Y;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            FurnishQuestion one = (FurnishQuestion)item;
            switch (key)
            {
                case "map": one.Map = Js.As<string>(value); return true;
                case "do": one.Do = Js.As<string>(value); return true;
                case "id": one.Id = Js.As<string>(value); return true;
                case "key": one.Key = Js.As<string>(value); return true;
                case "x": one.X = Js.As<double?>(value); return true;
                case "y": one.Y = Js.As<double?>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            FurnishQuestion one = (FurnishQuestion)item;
            return new FurnishQuestion { Map = one.Map, Do = one.Do, Id = one.Id, Key = one.Key, X = one.X, Y = one.Y };
        }
    }

    private sealed class FurnishingShape : Shape
    {
        private static readonly string[] s_names = { "kind", "name", "key", "category", "x", "y", "width", "height", "placementLayer", "supportsItems", "footprintWidth", "footprintHeight", "blocksMovement", "base", "seat", "act", "house" };
        public override string[] Names => s_names;
        public override object New() => new Furnishing();

        public override object? Get(object item, string key)
        {
            Furnishing one = (Furnishing)item;
            switch (key)
            {
                case "kind": return one.Kind;
                case "name": return one.Name;
                case "key": return one.Key;
                case "category": return one.Category;
                case "x": return one.X;
                case "y": return one.Y;
                case "width": return one.Width;
                case "height": return one.Height;
                case "placementLayer": return one.PlacementLayer;
                case "supportsItems": return one.SupportsItems;
                case "footprintWidth": return one.FootprintWidth;
                case "footprintHeight": return one.FootprintHeight;
                case "blocksMovement": return one.BlocksMovement;
                case "base": return one.Base;
                case "seat": return one.Seat;
                case "act": return one.Act;
                case "house": return one.House;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Furnishing one = (Furnishing)item;
            switch (key)
            {
                case "kind": one.Kind = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "key": one.Key = Js.As<string>(value); return true;
                case "category": one.Category = Js.As<string>(value); return true;
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "width": one.Width = Js.As<double>(value); return true;
                case "height": one.Height = Js.As<double>(value); return true;
                case "placementLayer": one.PlacementLayer = Js.As<string>(value); return true;
                case "supportsItems": one.SupportsItems = Js.As<bool>(value); return true;
                case "footprintWidth": one.FootprintWidth = Js.As<double?>(value); return true;
                case "footprintHeight": one.FootprintHeight = Js.As<double?>(value); return true;
                case "blocksMovement": one.BlocksMovement = Js.As<bool>(value); return true;
                case "base": one.Base = Js.As<Rows<Rows<double>>>(value); return true;
                case "seat": one.Seat = Js.As<SeatPlan>(value); return true;
                case "act": one.Act = Js.As<PieceAct>(value); return true;
                case "house": one.House = Js.As<HousePlan>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Furnishing one = (Furnishing)item;
            return new Furnishing { Kind = one.Kind, Name = one.Name, Key = one.Key, Category = one.Category, X = one.X, Y = one.Y, Width = one.Width, Height = one.Height, PlacementLayer = one.PlacementLayer, SupportsItems = one.SupportsItems, FootprintWidth = one.FootprintWidth, FootprintHeight = one.FootprintHeight, BlocksMovement = one.BlocksMovement, Base = one.Base, Seat = one.Seat, Act = one.Act, House = one.House };
        }
    }

    private sealed class Ghosts_NoteShape : Shape
    {
        private static readonly string[] s_names = { "id", "name", "picture", "map", "x", "y", "shown", "way" };
        public override string[] Names => s_names;
        public override object New() => new Ghosts.Note();

        public override object? Get(object item, string key)
        {
            Ghosts.Note one = (Ghosts.Note)item;
            switch (key)
            {
                case "id": return one.Id;
                case "name": return one.Name;
                case "picture": return one.Picture;
                case "map": return one.Map;
                case "x": return one.X;
                case "y": return one.Y;
                case "shown": return one.Shown;
                case "way": return one.Way;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Ghosts.Note one = (Ghosts.Note)item;
            switch (key)
            {
                case "id": one.Id = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "picture": one.Picture = Js.As<string>(value); return true;
                case "map": one.Map = Js.As<string>(value); return true;
                case "x": one.X = Js.As<double?>(value); return true;
                case "y": one.Y = Js.As<double?>(value); return true;
                case "shown": one.Shown = Js.As<double>(value); return true;
                case "way": one.Way = Js.As<int>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Ghosts.Note one = (Ghosts.Note)item;
            return new Ghosts.Note { Id = one.Id, Name = one.Name, Picture = one.Picture, Map = one.Map, X = one.X, Y = one.Y, Shown = one.Shown, Way = one.Way };
        }
    }

    private sealed class HandlingStateShape : Shape
    {
        private static readonly string[] s_names = { "piece", "hand", "going", "seat", "said" };
        public override string[] Names => s_names;
        public override object New() => new HandlingState();

        public override object? Get(object item, string key)
        {
            HandlingState one = (HandlingState)item;
            switch (key)
            {
                case "piece": return one.Piece;
                case "hand": return one.Hand;
                case "going": return one.Going;
                case "seat": return one.Seat;
                case "said": return one.Said;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            HandlingState one = (HandlingState)item;
            switch (key)
            {
                case "piece": one.Piece = Js.As<PieceShown>(value); return true;
                case "hand": one.Hand = Js.As<string>(value); return true;
                case "going": one.Going = Js.As<bool>(value); return true;
                case "seat": one.Seat = Js.As<SeatTaken>(value); return true;
                case "said": one.Said = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            HandlingState one = (HandlingState)item;
            return new HandlingState { Piece = one.Piece, Hand = one.Hand, Going = one.Going, Seat = one.Seat, Said = one.Said };
        }
    }

    private sealed class HouseBookShape : Shape
    {
        private static readonly string[] s_names = { "looks", "inside", "parcels" };
        public override string[] Names => s_names;
        public override object New() => new HouseBook();

        public override object? Get(object item, string key)
        {
            HouseBook one = (HouseBook)item;
            switch (key)
            {
                case "looks": return one.Looks;
                case "inside": return one.Inside;
                case "parcels": return one.Parcels;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            HouseBook one = (HouseBook)item;
            switch (key)
            {
                case "looks": one.Looks = Js.As<Rows<Furnishing>>(value); return true;
                case "inside": one.Inside = Js.As<Map>(value); return true;
                case "parcels": one.Parcels = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            HouseBook one = (HouseBook)item;
            return new HouseBook { Looks = one.Looks, Inside = one.Inside, Parcels = one.Parcels };
        }
    }

    private sealed class HouseParcelShape : Shape
    {
        private static readonly string[] s_names = { "inside", "top" };
        public override string[] Names => s_names;
        public override object New() => new HouseParcel();

        public override object? Get(object item, string key)
        {
            HouseParcel one = (HouseParcel)item;
            switch (key)
            {
                case "inside": return one.Inside;
                case "top": return one.Top;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            HouseParcel one = (HouseParcel)item;
            switch (key)
            {
                case "inside": one.Inside = Js.As<string>(value); return true;
                case "top": one.Top = Js.As<double>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            HouseParcel one = (HouseParcel)item;
            return new HouseParcel { Inside = one.Inside, Top = one.Top };
        }
    }

    private sealed class HousePlanShape : Shape
    {
        private static readonly string[] s_names = { "w", "h", "tall", "solid", "doors", "door", "back", "front" };
        public override string[] Names => s_names;
        public override object New() => new HousePlan();

        public override object? Get(object item, string key)
        {
            HousePlan one = (HousePlan)item;
            switch (key)
            {
                case "w": return one.W;
                case "h": return one.H;
                case "tall": return one.Tall;
                case "solid": return one.Solid;
                case "doors": return one.Doors;
                case "door": return one.Door;
                case "back": return one.Back;
                case "front": return one.Front;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            HousePlan one = (HousePlan)item;
            switch (key)
            {
                case "w": one.W = Js.As<double>(value); return true;
                case "h": one.H = Js.As<double>(value); return true;
                case "tall": one.Tall = Js.As<double>(value); return true;
                case "solid": one.Solid = Js.As<Rows<Rows<double>>>(value); return true;
                case "doors": one.Doors = Js.As<Rows<Rows<double>>>(value); return true;
                case "door": one.Door = Js.As<Rows<double>>(value); return true;
                case "back": one.Back = Js.As<Rows<double>>(value); return true;
                case "front": one.Front = Js.As<double>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            HousePlan one = (HousePlan)item;
            return new HousePlan { W = one.W, H = one.H, Tall = one.Tall, Solid = one.Solid, Doors = one.Doors, Door = one.Door, Back = one.Back, Front = one.Front };
        }
    }

    private sealed class HouseQuestionShape : Shape
    {
        private static readonly string[] s_names = { "look", "x", "y", "clear" };
        public override string[] Names => s_names;
        public override object New() => new HouseQuestion();

        public override object? Get(object item, string key)
        {
            HouseQuestion one = (HouseQuestion)item;
            switch (key)
            {
                case "look": return one.Look;
                case "x": return one.X;
                case "y": return one.Y;
                case "clear": return one.Clear;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            HouseQuestion one = (HouseQuestion)item;
            switch (key)
            {
                case "look": one.Look = Js.As<string>(value); return true;
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "clear": one.Clear = Js.As<bool?>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            HouseQuestion one = (HouseQuestion)item;
            return new HouseQuestion { Look = one.Look, X = one.X, Y = one.Y, Clear = one.Clear };
        }
    }

    private sealed class HttpOptionsShape : Shape
    {
        private static readonly string[] s_names = { "method", "headers", "body", "cache", "credentials", "referrerPolicy", "redirect", "signal" };
        public override string[] Names => s_names;
        public override object New() => new HttpOptions();

        public override object? Get(object item, string key)
        {
            HttpOptions one = (HttpOptions)item;
            switch (key)
            {
                case "method": return one.Method;
                case "headers": return one.Headers;
                case "body": return one.Body;
                case "cache": return one.Cache;
                case "credentials": return one.Credentials;
                case "referrerPolicy": return one.ReferrerPolicy;
                case "redirect": return one.Redirect;
                case "signal": return one.Signal;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            HttpOptions one = (HttpOptions)item;
            switch (key)
            {
                case "method": one.Method = Js.As<string>(value); return true;
                case "headers": one.Headers = Js.As<object>(value); return true;
                case "body": one.Body = Js.As<object>(value); return true;
                case "cache": one.Cache = Js.As<string>(value); return true;
                case "credentials": one.Credentials = Js.As<string>(value); return true;
                case "referrerPolicy": one.ReferrerPolicy = Js.As<string>(value); return true;
                case "redirect": one.Redirect = Js.As<string>(value); return true;
                case "signal": one.Signal = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            HttpOptions one = (HttpOptions)item;
            return new HttpOptions { Method = one.Method, Headers = one.Headers, Body = one.Body, Cache = one.Cache, Credentials = one.Credentials, ReferrerPolicy = one.ReferrerPolicy, Redirect = one.Redirect, Signal = one.Signal };
        }
    }

    private sealed class KeptSessionShape : Shape
    {
        private static readonly string[] s_names = { "userId", "accessToken", "homeserverUrl" };
        public override string[] Names => s_names;
        public override object New() => new KeptSession();

        public override object? Get(object item, string key)
        {
            KeptSession one = (KeptSession)item;
            switch (key)
            {
                case "userId": return one.UserId;
                case "accessToken": return one.AccessToken;
                case "homeserverUrl": return one.HomeserverUrl;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            KeptSession one = (KeptSession)item;
            switch (key)
            {
                case "userId": one.UserId = Js.As<object>(value); return true;
                case "accessToken": one.AccessToken = Js.As<object>(value); return true;
                case "homeserverUrl": one.HomeserverUrl = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            KeptSession one = (KeptSession)item;
            return new KeptSession { UserId = one.UserId, AccessToken = one.AccessToken, HomeserverUrl = one.HomeserverUrl };
        }
    }

    private sealed class LampShape : Shape
    {
        private static readonly string[] s_names = { "size", "at" };
        public override string[] Names => s_names;
        public override object New() => new Lamp();

        public override object? Get(object item, string key)
        {
            Lamp one = (Lamp)item;
            switch (key)
            {
                case "size": return one.Size;
                case "at": return one.At;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Lamp one = (Lamp)item;
            switch (key)
            {
                case "size": one.Size = Js.As<Rows<double>>(value); return true;
                case "at": one.At = Js.As<Rows<Rows<object>>>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Lamp one = (Lamp)item;
            return new Lamp { Size = one.Size, At = one.At };
        }
    }

    private sealed class LandChangeShape : Shape
    {
        private static readonly string[] s_names = { "map", "put", "gone", "ms" };
        public override string[] Names => s_names;
        public override object New() => new LandChange();

        public override object? Get(object item, string key)
        {
            LandChange one = (LandChange)item;
            switch (key)
            {
                case "map": return one.Map;
                case "put": return one.Put;
                case "gone": return one.Gone;
                case "ms": return one.Ms;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            LandChange one = (LandChange)item;
            switch (key)
            {
                case "map": one.Map = Js.As<string>(value); return true;
                case "put": one.Put = Js.As<Rows<Rows<object>>>(value); return true;
                case "gone": one.Gone = Js.As<Rows<string>>(value); return true;
                case "ms": one.Ms = Js.As<double?>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            LandChange one = (LandChange)item;
            return new LandChange { Map = one.Map, Put = one.Put, Gone = one.Gone, Ms = one.Ms };
        }
    }

    private sealed class LinePieceShape : Shape
    {
        private static readonly string[] s_names = { "text", "href" };
        public override string[] Names => s_names;
        public override object New() => new LinePiece();

        public override object? Get(object item, string key)
        {
            LinePiece one = (LinePiece)item;
            switch (key)
            {
                case "text": return one.Text;
                case "href": return one.Href;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            LinePiece one = (LinePiece)item;
            switch (key)
            {
                case "text": one.Text = Js.As<string>(value); return true;
                case "href": one.Href = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            LinePiece one = (LinePiece)item;
            return new LinePiece { Text = one.Text, Href = one.Href };
        }
    }

    private sealed class LiveAnswerShape : Shape
    {
        private static readonly string[] s_names = { "error", "rooms", "got", "mine", "count", "walls", "title", "picture" };
        public override string[] Names => s_names;
        public override object New() => new LiveAnswer();

        public override object? Get(object item, string key)
        {
            LiveAnswer one = (LiveAnswer)item;
            switch (key)
            {
                case "error": return one.Error;
                case "rooms": return one.Rooms;
                case "got": return one.Got;
                case "mine": return one.Mine;
                case "count": return one.Count;
                case "walls": return one.Walls;
                case "title": return one.Title;
                case "picture": return one.Picture;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            LiveAnswer one = (LiveAnswer)item;
            switch (key)
            {
                case "error": one.Error = Js.As<string>(value); return true;
                case "rooms": one.Rooms = Js.As<Rows<LiveChoice>>(value); return true;
                case "got": one.Got = Js.As<object>(value); return true;
                case "mine": one.Mine = Js.As<object>(value); return true;
                case "count": one.Count = Js.As<double?>(value); return true;
                case "walls": one.Walls = Js.As<double?>(value); return true;
                case "title": one.Title = Js.As<object>(value); return true;
                case "picture": one.Picture = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            LiveAnswer one = (LiveAnswer)item;
            return new LiveAnswer { Error = one.Error, Rooms = one.Rooms, Got = one.Got, Mine = one.Mine, Count = one.Count, Walls = one.Walls, Title = one.Title, Picture = one.Picture };
        }
    }

    private sealed class LiveChoiceShape : Shape
    {
        private static readonly string[] s_names = { "room", "name", "under" };
        public override string[] Names => s_names;
        public override object New() => new LiveChoice();

        public override object? Get(object item, string key)
        {
            LiveChoice one = (LiveChoice)item;
            switch (key)
            {
                case "room": return one.Room;
                case "name": return one.Name;
                case "under": return one.Under;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            LiveChoice one = (LiveChoice)item;
            switch (key)
            {
                case "room": one.Room = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "under": one.Under = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            LiveChoice one = (LiveChoice)item;
            return new LiveChoice { Room = one.Room, Name = one.Name, Under = one.Under };
        }
    }

    private sealed class LiveEventShape : Shape
    {
        private static readonly string[] s_names = { "data", "persisted" };
        public override string[] Names => s_names;
        public override object New() => new LiveEvent();

        public override object? Get(object item, string key)
        {
            LiveEvent one = (LiveEvent)item;
            switch (key)
            {
                case "data": return one.Data;
                case "persisted": return one.Persisted;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            LiveEvent one = (LiveEvent)item;
            switch (key)
            {
                case "data": one.Data = Js.As<object>(value); return true;
                case "persisted": one.Persisted = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            LiveEvent one = (LiveEvent)item;
            return new LiveEvent { Data = one.Data, Persisted = one.Persisted };
        }
    }

    private sealed class LiveHeardShape : Shape
    {
        private static readonly string[] s_names = { "t", "n", "id", "x", "y", "f", "s", "w", "z", "g", "you", "map", "players", "indoors", "rooms", "speech", "furniture", "parcels", "houses", "paint", "music", "film", "items", "body", "animals", "piece", "text", "who", "skill", "level", "animal", "at", "do", "got", "for", "is", "on", "why" };
        public override string[] Names => s_names;
        public override object New() => new LiveHeard();

        public override object? Get(object item, string key)
        {
            LiveHeard one = (LiveHeard)item;
            switch (key)
            {
                case "t": return one.T;
                case "n": return one.N;
                case "id": return one.Id;
                case "x": return one.X;
                case "y": return one.Y;
                case "f": return one.F;
                case "s": return one.S;
                case "w": return one.W;
                case "z": return one.Z;
                case "g": return one.G;
                case "you": return one.You;
                case "map": return one.Map;
                case "players": return one.Players;
                case "indoors": return one.Indoors;
                case "rooms": return one.Rooms;
                case "speech": return one.Speech;
                case "furniture": return one.Furniture;
                case "parcels": return one.Parcels;
                case "houses": return one.Houses;
                case "paint": return one.Paint;
                case "music": return one.Music;
                case "film": return one.Film;
                case "items": return one.Items;
                case "body": return one.Body;
                case "animals": return one.Animals;
                case "piece": return one.Piece;
                case "text": return one.Text;
                case "who": return one.Who;
                case "skill": return one.Skill;
                case "level": return one.Level;
                case "animal": return one.Animal;
                case "at": return one.At;
                case "do": return one.Do;
                case "got": return one.Got;
                case "for": return one.For;
                case "is": return one.Is;
                case "on": return one.On;
                case "why": return one.Why;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            LiveHeard one = (LiveHeard)item;
            switch (key)
            {
                case "t": one.T = Js.As<string>(value); return true;
                case "n": one.N = Js.As<object>(value); return true;
                case "id": one.Id = Js.As<object>(value); return true;
                case "x": one.X = Js.As<object>(value); return true;
                case "y": one.Y = Js.As<object>(value); return true;
                case "f": one.F = Js.As<object>(value); return true;
                case "s": one.S = Js.As<object>(value); return true;
                case "w": one.W = Js.As<object>(value); return true;
                case "z": one.Z = Js.As<object>(value); return true;
                case "g": one.G = Js.As<object>(value); return true;
                case "you": one.You = Js.As<string>(value); return true;
                case "map": one.Map = Js.As<object>(value); return true;
                case "players": one.Players = Js.As<object>(value); return true;
                case "indoors": one.Indoors = Js.As<object>(value); return true;
                case "rooms": one.Rooms = Js.As<object>(value); return true;
                case "speech": one.Speech = Js.As<object>(value); return true;
                case "furniture": one.Furniture = Js.As<object>(value); return true;
                case "parcels": one.Parcels = Js.As<object>(value); return true;
                case "houses": one.Houses = Js.As<object>(value); return true;
                case "paint": one.Paint = Js.As<object>(value); return true;
                case "music": one.Music = Js.As<object>(value); return true;
                case "film": one.Film = Js.As<object>(value); return true;
                case "items": one.Items = Js.As<object>(value); return true;
                case "body": one.Body = Js.As<object>(value); return true;
                case "animals": one.Animals = Js.As<object>(value); return true;
                case "piece": one.Piece = Js.As<object>(value); return true;
                case "text": one.Text = Js.As<object>(value); return true;
                case "who": one.Who = Js.As<object>(value); return true;
                case "skill": one.Skill = Js.As<object>(value); return true;
                case "level": one.Level = Js.As<object>(value); return true;
                case "animal": one.Animal = Js.As<object>(value); return true;
                case "at": one.At = Js.As<object>(value); return true;
                case "do": one.Do = Js.As<object>(value); return true;
                case "got": one.Got = Js.As<object>(value); return true;
                case "for": one.For = Js.As<object>(value); return true;
                case "is": one.Is = Js.As<object>(value); return true;
                case "on": one.On = Js.As<object>(value); return true;
                case "why": one.Why = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            LiveHeard one = (LiveHeard)item;
            return new LiveHeard { T = one.T, N = one.N, Id = one.Id, X = one.X, Y = one.Y, F = one.F, S = one.S, W = one.W, Z = one.Z, G = one.G, You = one.You, Map = one.Map, Players = one.Players, Indoors = one.Indoors, Rooms = one.Rooms, Speech = one.Speech, Furniture = one.Furniture, Parcels = one.Parcels, Houses = one.Houses, Paint = one.Paint, Music = one.Music, Film = one.Film, Items = one.Items, Body = one.Body, Animals = one.Animals, Piece = one.Piece, Text = one.Text, Who = one.Who, Skill = one.Skill, Level = one.Level, Animal = one.Animal, At = one.At, Do = one.Do, Got = one.Got, For = one.For, Is = one.Is, On = one.On, Why = one.Why };
        }
    }

    private sealed class LiveIndoorsShape : Shape
    {
        private static readonly string[] s_names = { "userId", "name", "avatarUrl", "map" };
        public override string[] Names => s_names;
        public override object New() => new LiveIndoors();

        public override object? Get(object item, string key)
        {
            LiveIndoors one = (LiveIndoors)item;
            switch (key)
            {
                case "userId": return one.UserId;
                case "name": return one.Name;
                case "avatarUrl": return one.AvatarUrl;
                case "map": return one.Map;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            LiveIndoors one = (LiveIndoors)item;
            switch (key)
            {
                case "userId": one.UserId = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "avatarUrl": one.AvatarUrl = Js.As<string>(value); return true;
                case "map": one.Map = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            LiveIndoors one = (LiveIndoors)item;
            return new LiveIndoors { UserId = one.UserId, Name = one.Name, AvatarUrl = one.AvatarUrl, Map = one.Map };
        }
    }

    private sealed class LiveInfoShape : Shape
    {
        private static readonly string[] s_names = { "you", "rooms", "speech", "furniture", "parcels", "houses", "paint", "music", "film", "items", "body", "animals" };
        public override string[] Names => s_names;
        public override object New() => new LiveInfo();

        public override object? Get(object item, string key)
        {
            LiveInfo one = (LiveInfo)item;
            switch (key)
            {
                case "you": return one.You;
                case "rooms": return one.Rooms;
                case "speech": return one.Speech;
                case "furniture": return one.Furniture;
                case "parcels": return one.Parcels;
                case "houses": return one.Houses;
                case "paint": return one.Paint;
                case "music": return one.Music;
                case "film": return one.Film;
                case "items": return one.Items;
                case "body": return one.Body;
                case "animals": return one.Animals;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            LiveInfo one = (LiveInfo)item;
            switch (key)
            {
                case "you": one.You = Js.As<string>(value); return true;
                case "rooms": one.Rooms = Js.As<object>(value); return true;
                case "speech": one.Speech = Js.As<bool>(value); return true;
                case "furniture": one.Furniture = Js.As<object>(value); return true;
                case "parcels": one.Parcels = Js.As<object>(value); return true;
                case "houses": one.Houses = Js.As<object>(value); return true;
                case "paint": one.Paint = Js.As<object>(value); return true;
                case "music": one.Music = Js.As<object>(value); return true;
                case "film": one.Film = Js.As<object>(value); return true;
                case "items": one.Items = Js.As<object>(value); return true;
                case "body": one.Body = Js.As<object>(value); return true;
                case "animals": one.Animals = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            LiveInfo one = (LiveInfo)item;
            return new LiveInfo { You = one.You, Rooms = one.Rooms, Speech = one.Speech, Furniture = one.Furniture, Parcels = one.Parcels, Houses = one.Houses, Paint = one.Paint, Music = one.Music, Film = one.Film, Items = one.Items, Body = one.Body, Animals = one.Animals };
        }
    }

    private sealed class LivePersonShape : Shape
    {
        private static readonly string[] s_names = { "userId", "name", "avatarUrl", "x", "y", "facing", "buildingId", "seat", "worn", "small", "ghost" };
        public override string[] Names => s_names;
        public override object New() => new LivePerson();

        public override object? Get(object item, string key)
        {
            LivePerson one = (LivePerson)item;
            switch (key)
            {
                case "userId": return one.UserId;
                case "name": return one.Name;
                case "avatarUrl": return one.AvatarUrl;
                case "x": return one.X;
                case "y": return one.Y;
                case "facing": return one.Facing;
                case "buildingId": return one.BuildingId;
                case "seat": return one.Seat;
                case "worn": return one.Worn;
                case "small": return one.Small;
                case "ghost": return one.Ghost;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            LivePerson one = (LivePerson)item;
            switch (key)
            {
                case "userId": one.UserId = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "avatarUrl": one.AvatarUrl = Js.As<string>(value); return true;
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "facing": one.Facing = Js.As<double>(value); return true;
                case "buildingId": one.BuildingId = Js.As<string>(value); return true;
                case "seat": one.Seat = Js.As<Rows<object>>(value); return true;
                case "worn": one.Worn = Js.As<Outfit>(value); return true;
                case "small": one.Small = Js.As<double>(value); return true;
                case "ghost": one.Ghost = Js.As<bool>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            LivePerson one = (LivePerson)item;
            return new LivePerson { UserId = one.UserId, Name = one.Name, AvatarUrl = one.AvatarUrl, X = one.X, Y = one.Y, Facing = one.Facing, BuildingId = one.BuildingId, Seat = one.Seat, Worn = one.Worn, Small = one.Small, Ghost = one.Ghost };
        }
    }

    private sealed class LivePlaceShape : Shape
    {
        private static readonly string[] s_names = { "map", "x", "y", "f" };
        public override string[] Names => s_names;
        public override object New() => new LivePlace();

        public override object? Get(object item, string key)
        {
            LivePlace one = (LivePlace)item;
            switch (key)
            {
                case "map": return one.Map;
                case "x": return one.X;
                case "y": return one.Y;
                case "f": return one.F;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            LivePlace one = (LivePlace)item;
            switch (key)
            {
                case "map": one.Map = Js.As<string>(value); return true;
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "f": one.F = Js.As<double>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            LivePlace one = (LivePlace)item;
            return new LivePlace { Map = one.Map, X = one.X, Y = one.Y, F = one.F };
        }
    }

    private sealed class LiveRoomShape : Shape
    {
        private static readonly string[] s_names = { "room", "name" };
        public override string[] Names => s_names;
        public override object New() => new LiveRoom();

        public override object? Get(object item, string key)
        {
            LiveRoom one = (LiveRoom)item;
            switch (key)
            {
                case "room": return one.Room;
                case "name": return one.Name;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            LiveRoom one = (LiveRoom)item;
            switch (key)
            {
                case "room": one.Room = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            LiveRoom one = (LiveRoom)item;
            return new LiveRoom { Room = one.Room, Name = one.Name };
        }
    }

    private sealed class LiveSentShape : Shape
    {
        private static readonly string[] s_names = { "t", "token", "map", "room", "id", "at", "x", "y", "f", "n", "who", "text", "do", "k", "seconds" };
        public override string[] Names => s_names;
        public override object New() => new LiveSent();

        public override object? Get(object item, string key)
        {
            LiveSent one = (LiveSent)item;
            switch (key)
            {
                case "t": return one.T;
                case "token": return one.Token;
                case "map": return one.Map;
                case "room": return one.Room;
                case "id": return one.Id;
                case "at": return one.At;
                case "x": return one.X;
                case "y": return one.Y;
                case "f": return one.F;
                case "n": return one.N;
                case "who": return one.Who;
                case "text": return one.Text;
                case "do": return one.Do;
                case "k": return one.K;
                case "seconds": return one.Seconds;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            LiveSent one = (LiveSent)item;
            switch (key)
            {
                case "t": one.T = Js.As<string>(value); return true;
                case "token": one.Token = Js.As<string>(value); return true;
                case "map": one.Map = Js.As<string>(value); return true;
                case "room": one.Room = Js.As<string>(value); return true;
                case "id": one.Id = Js.As<string>(value); return true;
                case "at": one.At = Js.As<double?>(value); return true;
                case "x": one.X = Js.As<double?>(value); return true;
                case "y": one.Y = Js.As<double?>(value); return true;
                case "f": one.F = Js.As<double?>(value); return true;
                case "n": one.N = Js.As<int?>(value); return true;
                case "who": one.Who = Js.As<string>(value); return true;
                case "text": one.Text = Js.As<string>(value); return true;
                case "do": one.Do = Js.As<string>(value); return true;
                case "k": one.K = Js.As<object>(value); return true;
                case "seconds": one.Seconds = Js.As<double?>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            LiveSent one = (LiveSent)item;
            return new LiveSent { T = one.T, Token = one.Token, Map = one.Map, Room = one.Room, Id = one.Id, At = one.At, X = one.X, Y = one.Y, F = one.F, N = one.N, Who = one.Who, Text = one.Text, Do = one.Do, K = one.K, Seconds = one.Seconds };
        }
    }

    private sealed class LiveStepShape : Shape
    {
        private static readonly string[] s_names = { "x", "y", "f" };
        public override string[] Names => s_names;
        public override object New() => new LiveStep();

        public override object? Get(object item, string key)
        {
            LiveStep one = (LiveStep)item;
            switch (key)
            {
                case "x": return one.X;
                case "y": return one.Y;
                case "f": return one.F;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            LiveStep one = (LiveStep)item;
            switch (key)
            {
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "f": one.F = Js.As<double>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            LiveStep one = (LiveStep)item;
            return new LiveStep { X = one.X, Y = one.Y, F = one.F };
        }
    }

    private sealed class MapShape : Shape
    {
        private static readonly string[] s_names = { "id", "name", "mapKind", "width", "height", "tileSize", "backgroundColor", "baseTileTextureUrl", "baseTileDefinitionKey", "tilesetKey", "canEdit", "parentBuildingId", "spawnTile", "plots", "groundTiles", "decorations", "buildings", "blockedTiles", "portals", "forest", "closed", "light", "paintable" };
        public override string[] Names => s_names;
        public override object New() => new Map();

        public override object? Get(object item, string key)
        {
            Map one = (Map)item;
            switch (key)
            {
                case "id": return one.Id;
                case "name": return one.Name;
                case "mapKind": return one.MapKind;
                case "width": return one.Width;
                case "height": return one.Height;
                case "tileSize": return one.TileSize;
                case "backgroundColor": return one.BackgroundColor;
                case "baseTileTextureUrl": return one.BaseTileTextureUrl;
                case "baseTileDefinitionKey": return one.BaseTileDefinitionKey;
                case "tilesetKey": return one.TilesetKey;
                case "canEdit": return one.CanEdit;
                case "parentBuildingId": return one.ParentBuildingId;
                case "spawnTile": return one.SpawnTile;
                case "plots": return one.Plots;
                case "groundTiles": return one.GroundTiles;
                case "decorations": return one.Decorations;
                case "buildings": return one.Buildings;
                case "blockedTiles": return one.BlockedTiles;
                case "portals": return one.Portals;
                case "forest": return one.Forest;
                case "closed": return one.Closed;
                case "light": return one.Light;
                case "paintable": return one.Paintable;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Map one = (Map)item;
            switch (key)
            {
                case "id": one.Id = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "mapKind": one.MapKind = Js.As<string>(value); return true;
                case "width": one.Width = Js.As<double>(value); return true;
                case "height": one.Height = Js.As<double>(value); return true;
                case "tileSize": one.TileSize = Js.As<double>(value); return true;
                case "backgroundColor": one.BackgroundColor = Js.As<string>(value); return true;
                case "baseTileTextureUrl": one.BaseTileTextureUrl = Js.As<string>(value); return true;
                case "baseTileDefinitionKey": one.BaseTileDefinitionKey = Js.As<string>(value); return true;
                case "tilesetKey": one.TilesetKey = Js.As<string>(value); return true;
                case "canEdit": one.CanEdit = Js.As<bool>(value); return true;
                case "parentBuildingId": one.ParentBuildingId = Js.As<string>(value); return true;
                case "spawnTile": one.SpawnTile = Js.As<Spot>(value); return true;
                case "plots": one.Plots = Js.As<Rows<Plot>>(value); return true;
                case "groundTiles": one.GroundTiles = Js.As<Rows<Piece>>(value); return true;
                case "decorations": one.Decorations = Js.As<Rows<Piece>>(value); return true;
                case "buildings": one.Buildings = Js.As<Rows<Building>>(value); return true;
                case "blockedTiles": one.BlockedTiles = Js.As<Rows<Box>>(value); return true;
                case "portals": one.Portals = Js.As<Rows<Portal>>(value); return true;
                case "forest": one.Forest = Js.As<Forest>(value); return true;
                case "closed": one.Closed = Js.As<bool?>(value); return true;
                case "light": one.Light = Js.As<Rows<double>>(value); return true;
                case "paintable": one.Paintable = Js.As<bool?>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Map one = (Map)item;
            return new Map { Id = one.Id, Name = one.Name, MapKind = one.MapKind, Width = one.Width, Height = one.Height, TileSize = one.TileSize, BackgroundColor = one.BackgroundColor, BaseTileTextureUrl = one.BaseTileTextureUrl, BaseTileDefinitionKey = one.BaseTileDefinitionKey, TilesetKey = one.TilesetKey, CanEdit = one.CanEdit, ParentBuildingId = one.ParentBuildingId, SpawnTile = one.SpawnTile, Plots = one.Plots, GroundTiles = one.GroundTiles, Decorations = one.Decorations, Buildings = one.Buildings, BlockedTiles = one.BlockedTiles, Portals = one.Portals, Forest = one.Forest, Closed = one.Closed, Light = one.Light, Paintable = one.Paintable };
        }
    }

    private sealed class MatrixBodyShape : Shape
    {
        private static readonly string[] s_names = { "user_id", "access_token", "retry_after_ms", "displayname", "avatar_url", "content_uri", "event_id", "name", "start", "end", "state", "chunk" };
        public override string[] Names => s_names;
        public override object New() => new MatrixBody();

        public override object? Get(object item, string key)
        {
            MatrixBody one = (MatrixBody)item;
            switch (key)
            {
                case "user_id": return one.UserId;
                case "access_token": return one.AccessToken;
                case "retry_after_ms": return one.RetryAfterMs;
                case "displayname": return one.DisplayName;
                case "avatar_url": return one.AvatarUrl;
                case "content_uri": return one.ContentUri;
                case "event_id": return one.EventId;
                case "name": return one.Name;
                case "start": return one.Start;
                case "end": return one.End;
                case "state": return one.State;
                case "chunk": return one.Chunk;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            MatrixBody one = (MatrixBody)item;
            switch (key)
            {
                case "user_id": one.UserId = Js.As<object>(value); return true;
                case "access_token": one.AccessToken = Js.As<object>(value); return true;
                case "retry_after_ms": one.RetryAfterMs = Js.As<object>(value); return true;
                case "displayname": one.DisplayName = Js.As<object>(value); return true;
                case "avatar_url": one.AvatarUrl = Js.As<object>(value); return true;
                case "content_uri": one.ContentUri = Js.As<object>(value); return true;
                case "event_id": one.EventId = Js.As<object>(value); return true;
                case "name": one.Name = Js.As<object>(value); return true;
                case "start": one.Start = Js.As<object>(value); return true;
                case "end": one.End = Js.As<object>(value); return true;
                case "state": one.State = Js.As<object>(value); return true;
                case "chunk": one.Chunk = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            MatrixBody one = (MatrixBody)item;
            return new MatrixBody { UserId = one.UserId, AccessToken = one.AccessToken, RetryAfterMs = one.RetryAfterMs, DisplayName = one.DisplayName, AvatarUrl = one.AvatarUrl, ContentUri = one.ContentUri, EventId = one.EventId, Name = one.Name, Start = one.Start, End = one.End, State = one.State, Chunk = one.Chunk };
        }
    }

    private sealed class MeetingStateShape : Shape
    {
        private static readonly string[] s_names = { "id", "name", "note", "deeds" };
        public override string[] Names => s_names;
        public override object New() => new MeetingState();

        public override object? Get(object item, string key)
        {
            MeetingState one = (MeetingState)item;
            switch (key)
            {
                case "id": return one.Id;
                case "name": return one.Name;
                case "note": return one.Note;
                case "deeds": return one.Deeds;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            MeetingState one = (MeetingState)item;
            switch (key)
            {
                case "id": one.Id = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "note": one.Note = Js.As<string>(value); return true;
                case "deeds": one.Deeds = Js.As<Rows<string>>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            MeetingState one = (MeetingState)item;
            return new MeetingState { Id = one.Id, Name = one.Name, Note = one.Note, Deeds = one.Deeds };
        }
    }

    private sealed class OutfitShape : Shape
    {
        private static readonly string[] s_names = { "face", "head", "hand" };
        public override string[] Names => s_names;
        public override object New() => new Outfit();

        public override object? Get(object item, string key)
        {
            Outfit one = (Outfit)item;
            switch (key)
            {
                case "face": return one.Face;
                case "head": return one.Head;
                case "hand": return one.Hand;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Outfit one = (Outfit)item;
            switch (key)
            {
                case "face": one.Face = Js.As<string>(value); return true;
                case "head": one.Head = Js.As<string>(value); return true;
                case "hand": one.Hand = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Outfit one = (Outfit)item;
            return new Outfit { Face = one.Face, Head = one.Head, Hand = one.Hand };
        }
    }

    private sealed class PaintBoxShape : Shape
    {
        private static readonly string[] s_names = { "grounds", "terrains", "tiles" };
        public override string[] Names => s_names;
        public override object New() => new PaintBox();

        public override object? Get(object item, string key)
        {
            PaintBox one = (PaintBox)item;
            switch (key)
            {
                case "grounds": return one.Grounds;
                case "terrains": return one.Terrains;
                case "tiles": return one.Tiles;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            PaintBox one = (PaintBox)item;
            switch (key)
            {
                case "grounds": one.Grounds = Js.As<Rows<PaintGround>>(value); return true;
                case "terrains": one.Terrains = Js.As<Rows<Terrain>>(value); return true;
                case "tiles": one.Tiles = Js.As<Rows<PaintTile>>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            PaintBox one = (PaintBox)item;
            return new PaintBox { Grounds = one.Grounds, Terrains = one.Terrains, Tiles = one.Tiles };
        }
    }

    private sealed class PaintGroundShape : Shape
    {
        private static readonly string[] s_names = { "key", "name", "tile", "x", "y" };
        public override string[] Names => s_names;
        public override object New() => new PaintGround();

        public override object? Get(object item, string key)
        {
            PaintGround one = (PaintGround)item;
            switch (key)
            {
                case "key": return one.Key;
                case "name": return one.Name;
                case "tile": return one.Tile;
                case "x": return one.X;
                case "y": return one.Y;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            PaintGround one = (PaintGround)item;
            switch (key)
            {
                case "key": one.Key = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "tile": one.Tile = Js.As<string>(value); return true;
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            PaintGround one = (PaintGround)item;
            return new PaintGround { Key = one.Key, Name = one.Name, Tile = one.Tile, X = one.X, Y = one.Y };
        }
    }

    private sealed class PaintQuestionShape : Shape
    {
        private static readonly string[] s_names = { "map", "do", "key", "at" };
        public override string[] Names => s_names;
        public override object New() => new PaintQuestion();

        public override object? Get(object item, string key)
        {
            PaintQuestion one = (PaintQuestion)item;
            switch (key)
            {
                case "map": return one.Map;
                case "do": return one.Do;
                case "key": return one.Key;
                case "at": return one.At;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            PaintQuestion one = (PaintQuestion)item;
            switch (key)
            {
                case "map": one.Map = Js.As<string>(value); return true;
                case "do": one.Do = Js.As<string>(value); return true;
                case "key": one.Key = Js.As<string>(value); return true;
                case "at": one.At = Js.As<Rows<double>>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            PaintQuestion one = (PaintQuestion)item;
            return new PaintQuestion { Map = one.Map, Do = one.Do, Key = one.Key, At = one.At };
        }
    }

    private sealed class PaintTileShape : Shape
    {
        private static readonly string[] s_names = { "key", "x", "y", "terrainKey", "terrainRole", "terrainDirection", "terrainAgainst", "terrainWeight" };
        public override string[] Names => s_names;
        public override object New() => new PaintTile();

        public override object? Get(object item, string key)
        {
            PaintTile one = (PaintTile)item;
            switch (key)
            {
                case "key": return one.Key;
                case "x": return one.X;
                case "y": return one.Y;
                case "terrainKey": return one.TerrainKey;
                case "terrainRole": return one.TerrainRole;
                case "terrainDirection": return one.TerrainDirection;
                case "terrainAgainst": return one.TerrainAgainst;
                case "terrainWeight": return one.TerrainWeight;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            PaintTile one = (PaintTile)item;
            switch (key)
            {
                case "key": one.Key = Js.As<string>(value); return true;
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "terrainKey": one.TerrainKey = Js.As<string>(value); return true;
                case "terrainRole": one.TerrainRole = Js.As<string>(value); return true;
                case "terrainDirection": one.TerrainDirection = Js.As<string>(value); return true;
                case "terrainAgainst": one.TerrainAgainst = Js.As<string>(value); return true;
                case "terrainWeight": one.TerrainWeight = Js.As<double>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            PaintTile one = (PaintTile)item;
            return new PaintTile { Key = one.Key, X = one.X, Y = one.Y, TerrainKey = one.TerrainKey, TerrainRole = one.TerrainRole, TerrainDirection = one.TerrainDirection, TerrainAgainst = one.TerrainAgainst, TerrainWeight = one.TerrainWeight };
        }
    }

    private sealed class PictureInfoShape : Shape
    {
        private static readonly string[] s_names = { "mimetype", "size", "w", "h" };
        public override string[] Names => s_names;
        public override object New() => new PictureInfo();

        public override object? Get(object item, string key)
        {
            PictureInfo one = (PictureInfo)item;
            switch (key)
            {
                case "mimetype": return one.MimeType;
                case "size": return one.Size;
                case "w": return one.W;
                case "h": return one.H;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            PictureInfo one = (PictureInfo)item;
            switch (key)
            {
                case "mimetype": one.MimeType = Js.As<string>(value); return true;
                case "size": one.Size = Js.As<double>(value); return true;
                case "w": one.W = Js.As<double?>(value); return true;
                case "h": one.H = Js.As<double?>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            PictureInfo one = (PictureInfo)item;
            return new PictureInfo { MimeType = one.MimeType, Size = one.Size, W = one.W, H = one.H };
        }
    }

    private sealed class PieceShape : Shape
    {
        private static readonly string[] s_names = { "x", "y", "width", "height", "id", "kind", "definitionKey", "zIndex", "color", "textureUrl", "blocksMovement", "rotation", "ownerMemberId", "isOwnedByLocalMember", "rooted" };
        public override string[] Names => s_names;
        public override object New() => new Piece();

        public override object? Get(object item, string key)
        {
            Piece one = (Piece)item;
            switch (key)
            {
                case "x": return one.X;
                case "y": return one.Y;
                case "width": return one.Width;
                case "height": return one.Height;
                case "id": return one.Id;
                case "kind": return one.Kind;
                case "definitionKey": return one.DefinitionKey;
                case "zIndex": return one.ZIndex;
                case "color": return one.Color;
                case "textureUrl": return one.TextureUrl;
                case "blocksMovement": return one.BlocksMovement;
                case "rotation": return one.Rotation;
                case "ownerMemberId": return one.OwnerMemberId;
                case "isOwnedByLocalMember": return one.IsOwnedByLocalMember;
                case "rooted": return one.Rooted;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Piece one = (Piece)item;
            switch (key)
            {
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "width": one.Width = Js.As<double>(value); return true;
                case "height": one.Height = Js.As<double>(value); return true;
                case "id": one.Id = Js.As<string>(value); return true;
                case "kind": one.Kind = Js.As<string>(value); return true;
                case "definitionKey": one.DefinitionKey = Js.As<string>(value); return true;
                case "zIndex": one.ZIndex = Js.As<double>(value); return true;
                case "color": one.Color = Js.As<string>(value); return true;
                case "textureUrl": one.TextureUrl = Js.As<string>(value); return true;
                case "blocksMovement": one.BlocksMovement = Js.As<bool>(value); return true;
                case "rotation": one.Rotation = Js.As<double>(value); return true;
                case "ownerMemberId": one.OwnerMemberId = Js.As<string>(value); return true;
                case "isOwnedByLocalMember": one.IsOwnedByLocalMember = Js.As<bool>(value); return true;
                case "rooted": one.Rooted = Js.As<bool?>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Piece one = (Piece)item;
            return new Piece { X = one.X, Y = one.Y, Width = one.Width, Height = one.Height, Id = one.Id, Kind = one.Kind, DefinitionKey = one.DefinitionKey, ZIndex = one.ZIndex, Color = one.Color, TextureUrl = one.TextureUrl, BlocksMovement = one.BlocksMovement, Rotation = one.Rotation, OwnerMemberId = one.OwnerMemberId, IsOwnedByLocalMember = one.IsOwnedByLocalMember, Rooted = one.Rooted };
        }
    }

    private sealed class PieceActShape : Shape
    {
        private static readonly string[] s_names = { "label", "said" };
        public override string[] Names => s_names;
        public override object New() => new PieceAct();

        public override object? Get(object item, string key)
        {
            PieceAct one = (PieceAct)item;
            switch (key)
            {
                case "label": return one.Label;
                case "said": return one.Said;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            PieceAct one = (PieceAct)item;
            switch (key)
            {
                case "label": one.Label = Js.As<string>(value); return true;
                case "said": one.Said = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            PieceAct one = (PieceAct)item;
            return new PieceAct { Label = one.Label, Said = one.Said };
        }
    }

    private sealed class PieceShownShape : Shape
    {
        private static readonly string[] s_names = { "id", "key", "use", "note" };
        public override string[] Names => s_names;
        public override object New() => new PieceShown();

        public override object? Get(object item, string key)
        {
            PieceShown one = (PieceShown)item;
            switch (key)
            {
                case "id": return one.Id;
                case "key": return one.Key;
                case "use": return one.Use;
                case "note": return one.Note;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            PieceShown one = (PieceShown)item;
            switch (key)
            {
                case "id": one.Id = Js.As<string>(value); return true;
                case "key": one.Key = Js.As<string>(value); return true;
                case "use": one.Use = Js.As<string>(value); return true;
                case "note": one.Note = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            PieceShown one = (PieceShown)item;
            return new PieceShown { Id = one.Id, Key = one.Key, Use = one.Use, Note = one.Note };
        }
    }

    private sealed class PlotShape : Shape
    {
        private static readonly string[] s_names = { "x", "y", "width", "height", "id", "name", "ownerMemberId", "ownerName", "isOwnedByLocalMember", "canEdit", "forSale", "claimable", "borderColor", "fillColor", "kept", "houseTop" };
        public override string[] Names => s_names;
        public override object New() => new Plot();

        public override object? Get(object item, string key)
        {
            Plot one = (Plot)item;
            switch (key)
            {
                case "x": return one.X;
                case "y": return one.Y;
                case "width": return one.Width;
                case "height": return one.Height;
                case "id": return one.Id;
                case "name": return one.Name;
                case "ownerMemberId": return one.OwnerMemberId;
                case "ownerName": return one.OwnerName;
                case "isOwnedByLocalMember": return one.IsOwnedByLocalMember;
                case "canEdit": return one.CanEdit;
                case "forSale": return one.ForSale;
                case "claimable": return one.Claimable;
                case "borderColor": return one.BorderColor;
                case "fillColor": return one.FillColor;
                case "kept": return one.Kept;
                case "houseTop": return one.HouseTop;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Plot one = (Plot)item;
            switch (key)
            {
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "width": one.Width = Js.As<double>(value); return true;
                case "height": one.Height = Js.As<double>(value); return true;
                case "id": one.Id = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "ownerMemberId": one.OwnerMemberId = Js.As<string>(value); return true;
                case "ownerName": one.OwnerName = Js.As<string>(value); return true;
                case "isOwnedByLocalMember": one.IsOwnedByLocalMember = Js.As<bool>(value); return true;
                case "canEdit": one.CanEdit = Js.As<bool>(value); return true;
                case "forSale": one.ForSale = Js.As<bool>(value); return true;
                case "claimable": one.Claimable = Js.As<bool>(value); return true;
                case "borderColor": one.BorderColor = Js.As<string>(value); return true;
                case "fillColor": one.FillColor = Js.As<string>(value); return true;
                case "kept": one.Kept = Js.As<bool?>(value); return true;
                case "houseTop": one.HouseTop = Js.As<double?>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Plot one = (Plot)item;
            return new Plot { X = one.X, Y = one.Y, Width = one.Width, Height = one.Height, Id = one.Id, Name = one.Name, OwnerMemberId = one.OwnerMemberId, OwnerName = one.OwnerName, IsOwnedByLocalMember = one.IsOwnedByLocalMember, CanEdit = one.CanEdit, ForSale = one.ForSale, Claimable = one.Claimable, BorderColor = one.BorderColor, FillColor = one.FillColor, Kept = one.Kept, HouseTop = one.HouseTop };
        }
    }

    private sealed class PortalShape : Shape
    {
        private static readonly string[] s_names = { "x", "y", "kind", "targetMapId", "targetX", "targetY", "buildingId", "color" };
        public override string[] Names => s_names;
        public override object New() => new Portal();

        public override object? Get(object item, string key)
        {
            Portal one = (Portal)item;
            switch (key)
            {
                case "x": return one.X;
                case "y": return one.Y;
                case "kind": return one.Kind;
                case "targetMapId": return one.TargetMapId;
                case "targetX": return one.TargetX;
                case "targetY": return one.TargetY;
                case "buildingId": return one.BuildingId;
                case "color": return one.Color;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Portal one = (Portal)item;
            switch (key)
            {
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "kind": one.Kind = Js.As<string>(value); return true;
                case "targetMapId": one.TargetMapId = Js.As<string>(value); return true;
                case "targetX": one.TargetX = Js.As<double>(value); return true;
                case "targetY": one.TargetY = Js.As<double>(value); return true;
                case "buildingId": one.BuildingId = Js.As<string>(value); return true;
                case "color": one.Color = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Portal one = (Portal)item;
            return new Portal { X = one.X, Y = one.Y, Kind = one.Kind, TargetMapId = one.TargetMapId, TargetX = one.TargetX, TargetY = one.TargetY, BuildingId = one.BuildingId, Color = one.Color };
        }
    }

    private sealed class PresenceShape : Shape
    {
        private static readonly string[] s_names = { "userId", "name", "avatarUrl", "buildingId", "x", "y", "facing" };
        public override string[] Names => s_names;
        public override object New() => new Presence();

        public override object? Get(object item, string key)
        {
            Presence one = (Presence)item;
            switch (key)
            {
                case "userId": return one.UserId;
                case "name": return one.Name;
                case "avatarUrl": return one.AvatarUrl;
                case "buildingId": return one.BuildingId;
                case "x": return one.X;
                case "y": return one.Y;
                case "facing": return one.Facing;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Presence one = (Presence)item;
            switch (key)
            {
                case "userId": one.UserId = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "avatarUrl": one.AvatarUrl = Js.As<string>(value); return true;
                case "buildingId": one.BuildingId = Js.As<string>(value); return true;
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "facing": one.Facing = Js.As<double?>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Presence one = (Presence)item;
            return new Presence { UserId = one.UserId, Name = one.Name, AvatarUrl = one.AvatarUrl, BuildingId = one.BuildingId, X = one.X, Y = one.Y, Facing = one.Facing };
        }
    }

    private sealed class RoomContentShape : Shape
    {
        private static readonly string[] s_names = { "msgtype", "body", "filename", "url", "info" };
        public override string[] Names => s_names;
        public override object New() => new RoomContent();

        public override object? Get(object item, string key)
        {
            RoomContent one = (RoomContent)item;
            switch (key)
            {
                case "msgtype": return one.MsgType;
                case "body": return one.Body;
                case "filename": return one.FileName;
                case "url": return one.Url;
                case "info": return one.Info;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            RoomContent one = (RoomContent)item;
            switch (key)
            {
                case "msgtype": one.MsgType = Js.As<string>(value); return true;
                case "body": one.Body = Js.As<string>(value); return true;
                case "filename": one.FileName = Js.As<string>(value); return true;
                case "url": one.Url = Js.As<string>(value); return true;
                case "info": one.Info = Js.As<PictureInfo>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            RoomContent one = (RoomContent)item;
            return new RoomContent { MsgType = one.MsgType, Body = one.Body, FileName = one.FileName, Url = one.Url, Info = one.Info };
        }
    }

    private sealed class RoomEventShape : Shape
    {
        private static readonly string[] s_names = { "type", "event_id", "sender", "origin_server_ts", "content" };
        public override string[] Names => s_names;
        public override object New() => new RoomEvent();

        public override object? Get(object item, string key)
        {
            RoomEvent one = (RoomEvent)item;
            switch (key)
            {
                case "type": return one.Type;
                case "event_id": return one.EventId;
                case "sender": return one.Sender;
                case "origin_server_ts": return one.At;
                case "content": return one.Content;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            RoomEvent one = (RoomEvent)item;
            switch (key)
            {
                case "type": one.Type = Js.As<string>(value); return true;
                case "event_id": one.EventId = Js.As<object>(value); return true;
                case "sender": one.Sender = Js.As<string>(value); return true;
                case "origin_server_ts": one.At = Js.As<double>(value); return true;
                case "content": one.Content = Js.As<RoomContent>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            RoomEvent one = (RoomEvent)item;
            return new RoomEvent { Type = one.Type, EventId = one.EventId, Sender = one.Sender, At = one.At, Content = one.Content };
        }
    }

    private sealed class RoomFilterShape : Shape
    {
        private static readonly string[] s_names = { "types", "lazy_load_members" };
        public override string[] Names => s_names;
        public override object New() => new RoomFilter();

        public override object? Get(object item, string key)
        {
            RoomFilter one = (RoomFilter)item;
            switch (key)
            {
                case "types": return one.Types;
                case "lazy_load_members": return one.LazyLoadMembers;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            RoomFilter one = (RoomFilter)item;
            switch (key)
            {
                case "types": one.Types = Js.As<Rows<string>>(value); return true;
                case "lazy_load_members": one.LazyLoadMembers = Js.As<bool>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            RoomFilter one = (RoomFilter)item;
            return new RoomFilter { Types = one.Types, LazyLoadMembers = one.LazyLoadMembers };
        }
    }

    private sealed class SceneShape : Shape
    {
        private static readonly string[] s_names = { "localMemberId", "startingMapId", "maps", "characters", "buildCatalogImageUrl", "buildCatalogTileSize", "buildCatalog", "buildWallSets", "paint", "artCredits", "houses", "items", "body", "animals" };
        public override string[] Names => s_names;
        public override object New() => new Scene();

        public override object? Get(object item, string key)
        {
            Scene one = (Scene)item;
            switch (key)
            {
                case "localMemberId": return one.LocalMemberId;
                case "startingMapId": return one.StartingMapId;
                case "maps": return one.Maps;
                case "characters": return one.Characters;
                case "buildCatalogImageUrl": return one.BuildCatalogImageUrl;
                case "buildCatalogTileSize": return one.BuildCatalogTileSize;
                case "buildCatalog": return one.BuildCatalog;
                case "buildWallSets": return one.BuildWallSets;
                case "paint": return one.Paint;
                case "artCredits": return one.ArtCredits;
                case "houses": return one.Houses;
                case "items": return one.Items;
                case "body": return one.Body;
                case "animals": return one.Animals;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Scene one = (Scene)item;
            switch (key)
            {
                case "localMemberId": one.LocalMemberId = Js.As<string>(value); return true;
                case "startingMapId": one.StartingMapId = Js.As<string>(value); return true;
                case "maps": one.Maps = Js.As<Rows<Map>>(value); return true;
                case "characters": one.Characters = Js.As<Rows<Character>>(value); return true;
                case "buildCatalogImageUrl": one.BuildCatalogImageUrl = Js.As<string>(value); return true;
                case "buildCatalogTileSize": one.BuildCatalogTileSize = Js.As<double>(value); return true;
                case "buildCatalog": one.BuildCatalog = Js.As<Rows<Furnishing>>(value); return true;
                case "buildWallSets": one.BuildWallSets = Js.As<Rows<WallSet>>(value); return true;
                case "paint": one.Paint = Js.As<PaintBox>(value); return true;
                case "artCredits": one.ArtCredits = Js.As<Rows<Credit>>(value); return true;
                case "houses": one.Houses = Js.As<HouseBook>(value); return true;
                case "items": one.Items = Js.As<ThingBook>(value); return true;
                case "body": one.Body = Js.As<BodyBook>(value); return true;
                case "animals": one.Animals = Js.As<AnimalBook>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Scene one = (Scene)item;
            return new Scene { LocalMemberId = one.LocalMemberId, StartingMapId = one.StartingMapId, Maps = one.Maps, Characters = one.Characters, BuildCatalogImageUrl = one.BuildCatalogImageUrl, BuildCatalogTileSize = one.BuildCatalogTileSize, BuildCatalog = one.BuildCatalog, BuildWallSets = one.BuildWallSets, Paint = one.Paint, ArtCredits = one.ArtCredits, Houses = one.Houses, Items = one.Items, Body = one.Body, Animals = one.Animals };
        }
    }

    private sealed class SeatPlanShape : Shape
    {
        private static readonly string[] s_names = { "lift", "behind", "places" };
        public override string[] Names => s_names;
        public override object New() => new SeatPlan();

        public override object? Get(object item, string key)
        {
            SeatPlan one = (SeatPlan)item;
            switch (key)
            {
                case "lift": return one.Lift;
                case "behind": return one.Behind;
                case "places": return one.Places;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            SeatPlan one = (SeatPlan)item;
            switch (key)
            {
                case "lift": one.Lift = Js.As<double>(value); return true;
                case "behind": one.Behind = Js.As<bool>(value); return true;
                case "places": one.Places = Js.As<Rows<double>>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            SeatPlan one = (SeatPlan)item;
            return new SeatPlan { Lift = one.Lift, Behind = one.Behind, Places = one.Places };
        }
    }

    private sealed class SeatTakenShape : Shape
    {
        private static readonly string[] s_names = { "id", "place" };
        public override string[] Names => s_names;
        public override object New() => new SeatTaken();

        public override object? Get(object item, string key)
        {
            SeatTaken one = (SeatTaken)item;
            switch (key)
            {
                case "id": return one.Id;
                case "place": return one.Place;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            SeatTaken one = (SeatTaken)item;
            switch (key)
            {
                case "id": one.Id = Js.As<string>(value); return true;
                case "place": one.Place = Js.As<double>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            SeatTaken one = (SeatTaken)item;
            return new SeatTaken { Id = one.Id, Place = one.Place };
        }
    }

    private sealed class SignInNameShape : Shape
    {
        private static readonly string[] s_names = { "type", "user" };
        public override string[] Names => s_names;
        public override object New() => new SignInName();

        public override object? Get(object item, string key)
        {
            SignInName one = (SignInName)item;
            switch (key)
            {
                case "type": return one.Type;
                case "user": return one.User;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            SignInName one = (SignInName)item;
            switch (key)
            {
                case "type": one.Type = Js.As<string>(value); return true;
                case "user": one.User = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            SignInName one = (SignInName)item;
            return new SignInName { Type = one.Type, User = one.User };
        }
    }

    private sealed class SignInQuestionShape : Shape
    {
        private static readonly string[] s_names = { "type", "identifier", "password", "initial_device_display_name" };
        public override string[] Names => s_names;
        public override object New() => new SignInQuestion();

        public override object? Get(object item, string key)
        {
            SignInQuestion one = (SignInQuestion)item;
            switch (key)
            {
                case "type": return one.Type;
                case "identifier": return one.Identifier;
                case "password": return one.Password;
                case "initial_device_display_name": return one.Device;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            SignInQuestion one = (SignInQuestion)item;
            switch (key)
            {
                case "type": one.Type = Js.As<string>(value); return true;
                case "identifier": one.Identifier = Js.As<SignInName>(value); return true;
                case "password": one.Password = Js.As<string>(value); return true;
                case "initial_device_display_name": one.Device = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            SignInQuestion one = (SignInQuestion)item;
            return new SignInQuestion { Type = one.Type, Identifier = one.Identifier, Password = one.Password, Device = one.Device };
        }
    }

    private sealed class SkillShape : Shape
    {
        private static readonly string[] s_names = { "key", "name", "thing", "least", "more", "says" };
        public override string[] Names => s_names;
        public override object New() => new Skill();

        public override object? Get(object item, string key)
        {
            Skill one = (Skill)item;
            switch (key)
            {
                case "key": return one.Key;
                case "name": return one.Name;
                case "thing": return one.Thing;
                case "least": return one.Least;
                case "more": return one.More;
                case "says": return one.Says;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Skill one = (Skill)item;
            switch (key)
            {
                case "key": one.Key = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "thing": one.Thing = Js.As<string>(value); return true;
                case "least": one.Least = Js.As<double>(value); return true;
                case "more": one.More = Js.As<double>(value); return true;
                case "says": one.Says = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Skill one = (Skill)item;
            return new Skill { Key = one.Key, Name = one.Name, Thing = one.Thing, Least = one.Least, More = one.More, Says = one.Says };
        }
    }

    private sealed class SkyTrialShape : Shape
    {
        private static readonly string[] s_names = { "at", "hour", "weather", "side", "wet", "flash" };
        public override string[] Names => s_names;
        public override object New() => new SkyTrial();

        public override object? Get(object item, string key)
        {
            SkyTrial one = (SkyTrial)item;
            switch (key)
            {
                case "at": return one.At;
                case "hour": return one.Hour;
                case "weather": return one.Weather;
                case "side": return one.Side;
                case "wet": return one.Wet;
                case "flash": return one.Flash;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            SkyTrial one = (SkyTrial)item;
            switch (key)
            {
                case "at": one.At = Js.As<double?>(value); return true;
                case "hour": one.Hour = Js.As<double?>(value); return true;
                case "weather": one.Weather = Js.As<int?>(value); return true;
                case "side": one.Side = Js.As<double?>(value); return true;
                case "wet": one.Wet = Js.As<double?>(value); return true;
                case "flash": one.Flash = Js.As<double?>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            SkyTrial one = (SkyTrial)item;
            return new SkyTrial { At = one.At, Hour = one.Hour, Weather = one.Weather, Side = one.Side, Wet = one.Wet, Flash = one.Flash };
        }
    }

    private sealed class Speech_TallyShape : Shape
    {
        private static readonly string[] s_names = { "asked", "said", "passed", "failed" };
        public override string[] Names => s_names;
        public override object New() => new Speech.Tally();

        public override object? Get(object item, string key)
        {
            Speech.Tally one = (Speech.Tally)item;
            switch (key)
            {
                case "asked": return one.Asked;
                case "said": return one.Said;
                case "passed": return one.Passed;
                case "failed": return one.Failed;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Speech.Tally one = (Speech.Tally)item;
            switch (key)
            {
                case "asked": one.Asked = Js.As<double>(value); return true;
                case "said": one.Said = Js.As<double>(value); return true;
                case "passed": one.Passed = Js.As<double>(value); return true;
                case "failed": one.Failed = Js.As<double>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Speech.Tally one = (Speech.Tally)item;
            return new Speech.Tally { Asked = one.Asked, Said = one.Said, Passed = one.Passed, Failed = one.Failed };
        }
    }

    private sealed class SpotShape : Shape
    {
        private static readonly string[] s_names = { "x", "y" };
        public override string[] Names => s_names;
        public override object New() => new Spot();

        public override object? Get(object item, string key)
        {
            Spot one = (Spot)item;
            switch (key)
            {
                case "x": return one.X;
                case "y": return one.Y;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Spot one = (Spot)item;
            switch (key)
            {
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Spot one = (Spot)item;
            return new Spot { X = one.X, Y = one.Y };
        }
    }

    private sealed class SwayShape : Shape
    {
        private static readonly string[] s_names = { "top", "rows", "reach", "least", "slide" };
        public override string[] Names => s_names;
        public override object New() => new Sway();

        public override object? Get(object item, string key)
        {
            Sway one = (Sway)item;
            switch (key)
            {
                case "top": return one.Top;
                case "rows": return one.Rows;
                case "reach": return one.Reach;
                case "least": return one.Least;
                case "slide": return one.Slide;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Sway one = (Sway)item;
            switch (key)
            {
                case "top": one.Top = Js.As<double>(value); return true;
                case "rows": one.Rows = Js.As<double>(value); return true;
                case "reach": one.Reach = Js.As<double>(value); return true;
                case "least": one.Least = Js.As<double?>(value); return true;
                case "slide": one.Slide = Js.As<double?>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Sway one = (Sway)item;
            return new Sway { Top = one.Top, Rows = one.Rows, Reach = one.Reach, Least = one.Least, Slide = one.Slide };
        }
    }

    private sealed class TendedShape : Shape
    {
        private static readonly string[] s_names = { "animal", "id", "do", "key", "got", "says" };
        public override string[] Names => s_names;
        public override object New() => new Tended();

        public override object? Get(object item, string key)
        {
            Tended one = (Tended)item;
            switch (key)
            {
                case "animal": return one.Animal;
                case "id": return one.Id;
                case "do": return one.Do;
                case "key": return one.Key;
                case "got": return one.Got;
                case "says": return one.Says;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Tended one = (Tended)item;
            switch (key)
            {
                case "animal": one.Animal = Js.As<string>(value); return true;
                case "id": one.Id = Js.As<string>(value); return true;
                case "do": one.Do = Js.As<string>(value); return true;
                case "key": one.Key = Js.As<string>(value); return true;
                case "got": one.Got = Js.As<object>(value); return true;
                case "says": one.Says = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Tended one = (Tended)item;
            return new Tended { Animal = one.Animal, Id = one.Id, Do = one.Do, Key = one.Key, Got = one.Got, Says = one.Says };
        }
    }

    private sealed class TerrainShape : Shape
    {
        private static readonly string[] s_names = { "key", "name", "priority" };
        public override string[] Names => s_names;
        public override object New() => new Terrain();

        public override object? Get(object item, string key)
        {
            Terrain one = (Terrain)item;
            switch (key)
            {
                case "key": return one.Key;
                case "name": return one.Name;
                case "priority": return one.Priority;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Terrain one = (Terrain)item;
            switch (key)
            {
                case "key": one.Key = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "priority": one.Priority = Js.As<double>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Terrain one = (Terrain)item;
            return new Terrain { Key = one.Key, Name = one.Name, Priority = one.Priority };
        }
    }

    private sealed class TextLinkShape : Shape
    {
        private static readonly string[] s_names = { "at", "end", "href" };
        public override string[] Names => s_names;
        public override object New() => new TextLink();

        public override object? Get(object item, string key)
        {
            TextLink one = (TextLink)item;
            switch (key)
            {
                case "at": return one.At;
                case "end": return one.End;
                case "href": return one.Href;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            TextLink one = (TextLink)item;
            switch (key)
            {
                case "at": one.At = Js.As<int>(value); return true;
                case "end": one.End = Js.As<int>(value); return true;
                case "href": one.Href = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            TextLink one = (TextLink)item;
            return new TextLink { At = one.At, End = one.End, Href = one.Href };
        }
    }

    private sealed class ThingShape : Shape
    {
        private static readonly string[] s_names = { "key", "name", "slot", "right", "low", "hint", "use", "at" };
        public override string[] Names => s_names;
        public override object New() => new Thing();

        public override object? Get(object item, string key)
        {
            Thing one = (Thing)item;
            switch (key)
            {
                case "key": return one.Key;
                case "name": return one.Name;
                case "slot": return one.Slot;
                case "right": return one.Right;
                case "low": return one.Low;
                case "hint": return one.Hint;
                case "use": return one.Use;
                case "at": return one.At;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            Thing one = (Thing)item;
            switch (key)
            {
                case "key": one.Key = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "slot": one.Slot = Js.As<string>(value); return true;
                case "right": one.Right = Js.As<double>(value); return true;
                case "low": one.Low = Js.As<double>(value); return true;
                case "hint": one.Hint = Js.As<string>(value); return true;
                case "use": one.Use = Js.As<ThingUse>(value); return true;
                case "at": one.At = Js.As<Rows<double>>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            Thing one = (Thing)item;
            return new Thing { Key = one.Key, Name = one.Name, Slot = one.Slot, Right = one.Right, Low = one.Low, Hint = one.Hint, Use = one.Use, At = one.At };
        }
    }

    private sealed class ThingBookShape : Shape
    {
        private static readonly string[] s_names = { "tile", "stack", "room", "hand", "makes", "powers", "far", "marks", "kinds" };
        public override string[] Names => s_names;
        public override object New() => new ThingBook();

        public override object? Get(object item, string key)
        {
            ThingBook one = (ThingBook)item;
            switch (key)
            {
                case "tile": return one.Tile;
                case "stack": return one.Stack;
                case "room": return one.Room;
                case "hand": return one.Hand;
                case "makes": return one.Makes;
                case "powers": return one.Powers;
                case "far": return one.Far;
                case "marks": return one.Marks;
                case "kinds": return one.Kinds;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            ThingBook one = (ThingBook)item;
            switch (key)
            {
                case "tile": one.Tile = Js.As<double?>(value); return true;
                case "stack": one.Stack = Js.As<double>(value); return true;
                case "room": one.Room = Js.As<double>(value); return true;
                case "hand": one.Hand = Js.As<Rows<double>>(value); return true;
                case "makes": one.Makes = Js.As<object>(value); return true;
                case "powers": one.Powers = Js.As<object>(value); return true;
                case "far": one.Far = Js.As<string>(value); return true;
                case "marks": one.Marks = Js.As<object>(value); return true;
                case "kinds": one.Kinds = Js.As<Rows<Thing>>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            ThingBook one = (ThingBook)item;
            return new ThingBook { Tile = one.Tile, Stack = one.Stack, Room = one.Room, Hand = one.Hand, Makes = one.Makes, Powers = one.Powers, Far = one.Far, Marks = one.Marks, Kinds = one.Kinds };
        }
    }

    private sealed class ThingUseShape : Shape
    {
        private static readonly string[] s_names = { "do", "label", "at", "held" };
        public override string[] Names => s_names;
        public override object New() => new ThingUse();

        public override object? Get(object item, string key)
        {
            ThingUse one = (ThingUse)item;
            switch (key)
            {
                case "do": return one.Do;
                case "label": return one.Label;
                case "at": return one.At;
                case "held": return one.Held;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            ThingUse one = (ThingUse)item;
            switch (key)
            {
                case "do": one.Do = Js.As<string>(value); return true;
                case "label": one.Label = Js.As<string>(value); return true;
                case "at": one.At = Js.As<Rows<string>>(value); return true;
                case "held": one.Held = Js.As<bool>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            ThingUse one = (ThingUse)item;
            return new ThingUse { Do = one.Do, Label = one.Label, At = one.At, Held = one.Held };
        }
    }

    private sealed class TileDefinitionShape : Shape
    {
        private static readonly string[] s_names = { "key", "name", "kind", "x", "y", "width", "height", "collision", "collisionStates", "terrainKey", "terrainRole", "terrainDirection", "terrainAgainst", "terrainWeight" };
        public override string[] Names => s_names;
        public override object New() => new TileDefinition();

        public override object? Get(object item, string key)
        {
            TileDefinition one = (TileDefinition)item;
            switch (key)
            {
                case "key": return one.Key;
                case "name": return one.Name;
                case "kind": return one.Kind;
                case "x": return one.X;
                case "y": return one.Y;
                case "width": return one.Width;
                case "height": return one.Height;
                case "collision": return one.Collision;
                case "collisionStates": return one.CollisionStates;
                case "terrainKey": return one.TerrainKey;
                case "terrainRole": return one.TerrainRole;
                case "terrainDirection": return one.TerrainDirection;
                case "terrainAgainst": return one.TerrainAgainst;
                case "terrainWeight": return one.TerrainWeight;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            TileDefinition one = (TileDefinition)item;
            switch (key)
            {
                case "key": one.Key = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "kind": one.Kind = Js.As<string>(value); return true;
                case "x": one.X = Js.As<double>(value); return true;
                case "y": one.Y = Js.As<double>(value); return true;
                case "width": one.Width = Js.As<double>(value); return true;
                case "height": one.Height = Js.As<double>(value); return true;
                case "collision": one.Collision = Js.As<Rows<bool>>(value); return true;
                case "collisionStates": one.CollisionStates = Js.As<Rows<string>>(value); return true;
                case "terrainKey": one.TerrainKey = Js.As<string>(value); return true;
                case "terrainRole": one.TerrainRole = Js.As<string>(value); return true;
                case "terrainDirection": one.TerrainDirection = Js.As<string>(value); return true;
                case "terrainAgainst": one.TerrainAgainst = Js.As<string>(value); return true;
                case "terrainWeight": one.TerrainWeight = Js.As<double>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            TileDefinition one = (TileDefinition)item;
            return new TileDefinition { Key = one.Key, Name = one.Name, Kind = one.Kind, X = one.X, Y = one.Y, Width = one.Width, Height = one.Height, Collision = one.Collision, CollisionStates = one.CollisionStates, TerrainKey = one.TerrainKey, TerrainRole = one.TerrainRole, TerrainDirection = one.TerrainDirection, TerrainAgainst = one.TerrainAgainst, TerrainWeight = one.TerrainWeight };
        }
    }

    private sealed class TilesetFileShape : Shape
    {
        private static readonly string[] s_names = { "image", "tileSize", "definitions", "terrains", "frames", "sway", "lamps", "panes" };
        public override string[] Names => s_names;
        public override object New() => new TilesetFile();

        public override object? Get(object item, string key)
        {
            TilesetFile one = (TilesetFile)item;
            switch (key)
            {
                case "image": return one.Image;
                case "tileSize": return one.TileSize;
                case "definitions": return one.Definitions;
                case "terrains": return one.Terrains;
                case "frames": return one.Frames;
                case "sway": return one.Sway;
                case "lamps": return one.Lamps;
                case "panes": return one.Panes;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            TilesetFile one = (TilesetFile)item;
            switch (key)
            {
                case "image": one.Image = Js.As<string>(value); return true;
                case "tileSize": one.TileSize = Js.As<double>(value); return true;
                case "definitions": one.Definitions = Js.As<object>(value); return true;
                case "terrains": one.Terrains = Js.As<object>(value); return true;
                case "frames": one.Frames = Js.As<object>(value); return true;
                case "sway": one.Sway = Js.As<object>(value); return true;
                case "lamps": one.Lamps = Js.As<object>(value); return true;
                case "panes": one.Panes = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            TilesetFile one = (TilesetFile)item;
            return new TilesetFile { Image = one.Image, TileSize = one.TileSize, Definitions = one.Definitions, Terrains = one.Terrains, Frames = one.Frames, Sway = one.Sway, Lamps = one.Lamps, Panes = one.Panes };
        }
    }

    private sealed class ToldByShape : Shape
    {
        private static readonly string[] s_names = { "map", "by" };
        public override string[] Names => s_names;
        public override object New() => new ToldBy();

        public override object? Get(object item, string key)
        {
            ToldBy one = (ToldBy)item;
            switch (key)
            {
                case "map": return one.Map;
                case "by": return one.By;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            ToldBy one = (ToldBy)item;
            switch (key)
            {
                case "map": one.Map = Js.As<string>(value); return true;
                case "by": one.By = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            ToldBy one = (ToldBy)item;
            return new ToldBy { Map = one.Map, By = one.By };
        }
    }

    private sealed class ToldChangesShape : Shape
    {
        private static readonly string[] s_names = { "maps", "taken", "houses", "paint", "lying", "soil", "animals" };
        public override string[] Names => s_names;
        public override object New() => new ToldChanges();

        public override object? Get(object item, string key)
        {
            ToldChanges one = (ToldChanges)item;
            switch (key)
            {
                case "maps": return one.Maps;
                case "taken": return one.Taken;
                case "houses": return one.Houses;
                case "paint": return one.Paint;
                case "lying": return one.Lying;
                case "soil": return one.Soil;
                case "animals": return one.Animals;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            ToldChanges one = (ToldChanges)item;
            switch (key)
            {
                case "maps": one.Maps = Js.As<object>(value); return true;
                case "taken": one.Taken = Js.As<Rows<string>>(value); return true;
                case "houses": one.Houses = Js.As<object>(value); return true;
                case "paint": one.Paint = Js.As<object>(value); return true;
                case "lying": one.Lying = Js.As<object>(value); return true;
                case "soil": one.Soil = Js.As<object>(value); return true;
                case "animals": one.Animals = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            ToldChanges one = (ToldChanges)item;
            return new ToldChanges { Maps = one.Maps, Taken = one.Taken, Houses = one.Houses, Paint = one.Paint, Lying = one.Lying, Soil = one.Soil, Animals = one.Animals };
        }
    }

    private sealed class ToldDeedShape : Shape
    {
        private static readonly string[] s_names = { "id", "do", "key", "piece", "to", "got" };
        public override string[] Names => s_names;
        public override object New() => new ToldDeed();

        public override object? Get(object item, string key)
        {
            ToldDeed one = (ToldDeed)item;
            switch (key)
            {
                case "id": return one.Id;
                case "do": return one.Do;
                case "key": return one.Key;
                case "piece": return one.Piece;
                case "to": return one.To;
                case "got": return one.Got;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            ToldDeed one = (ToldDeed)item;
            switch (key)
            {
                case "id": one.Id = Js.As<string>(value); return true;
                case "do": one.Do = Js.As<string>(value); return true;
                case "key": one.Key = Js.As<string>(value); return true;
                case "piece": one.Piece = Js.As<string>(value); return true;
                case "to": one.To = Js.As<Rows<Rows<double>>>(value); return true;
                case "got": one.Got = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            ToldDeed one = (ToldDeed)item;
            return new ToldDeed { Id = one.Id, Do = one.Do, Key = one.Key, Piece = one.Piece, To = one.To, Got = one.Got };
        }
    }

    private sealed class ToldLevelShape : Shape
    {
        private static readonly string[] s_names = { "id", "skill", "level" };
        public override string[] Names => s_names;
        public override object New() => new ToldLevel();

        public override object? Get(object item, string key)
        {
            ToldLevel one = (ToldLevel)item;
            switch (key)
            {
                case "id": return one.Id;
                case "skill": return one.Skill;
                case "level": return one.Level;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            ToldLevel one = (ToldLevel)item;
            switch (key)
            {
                case "id": one.Id = Js.As<string>(value); return true;
                case "skill": one.Skill = Js.As<string>(value); return true;
                case "level": one.Level = Js.As<double>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            ToldLevel one = (ToldLevel)item;
            return new ToldLevel { Id = one.Id, Skill = one.Skill, Level = one.Level };
        }
    }

    private sealed class ToldThingsShape : Shape
    {
        private static readonly string[] s_names = { "lying", "soil", "buried", "on" };
        public override string[] Names => s_names;
        public override object New() => new ToldThings();

        public override object? Get(object item, string key)
        {
            ToldThings one = (ToldThings)item;
            switch (key)
            {
                case "lying": return one.Lying;
                case "soil": return one.Soil;
                case "buried": return one.Buried;
                case "on": return one.On;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            ToldThings one = (ToldThings)item;
            switch (key)
            {
                case "lying": one.Lying = Js.As<object>(value); return true;
                case "soil": one.Soil = Js.As<object>(value); return true;
                case "buried": one.Buried = Js.As<Rows<Rows<object>>>(value); return true;
                case "on": one.On = Js.As<object>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            ToldThings one = (ToldThings)item;
            return new ToldThings { Lying = one.Lying, Soil = one.Soil, Buried = one.Buried, On = one.On };
        }
    }

    private sealed class WallSetShape : Shape
    {
        private static readonly string[] s_names = { "layout", "key", "name", "imageUrl", "tileSize", "originX", "originY", "columns", "rows", "frameCount", "previewFrame", "topColor", "faceColor" };
        public override string[] Names => s_names;
        public override object New() => new WallSet();

        public override object? Get(object item, string key)
        {
            WallSet one = (WallSet)item;
            switch (key)
            {
                case "layout": return one.Layout;
                case "key": return one.Key;
                case "name": return one.Name;
                case "imageUrl": return one.ImageUrl;
                case "tileSize": return one.TileSize;
                case "originX": return one.OriginX;
                case "originY": return one.OriginY;
                case "columns": return one.Columns;
                case "rows": return one.Rows;
                case "frameCount": return one.FrameCount;
                case "previewFrame": return one.PreviewFrame;
                case "topColor": return one.TopColor;
                case "faceColor": return one.FaceColor;
                default: return null;
            }
        }

        public override bool Set(object item, string key, object? value)
        {
            WallSet one = (WallSet)item;
            switch (key)
            {
                case "layout": one.Layout = Js.As<string>(value); return true;
                case "key": one.Key = Js.As<string>(value); return true;
                case "name": one.Name = Js.As<string>(value); return true;
                case "imageUrl": one.ImageUrl = Js.As<string>(value); return true;
                case "tileSize": one.TileSize = Js.As<double>(value); return true;
                case "originX": one.OriginX = Js.As<double>(value); return true;
                case "originY": one.OriginY = Js.As<double>(value); return true;
                case "columns": one.Columns = Js.As<double>(value); return true;
                case "rows": one.Rows = Js.As<double>(value); return true;
                case "frameCount": one.FrameCount = Js.As<double>(value); return true;
                case "previewFrame": one.PreviewFrame = Js.As<double>(value); return true;
                case "topColor": one.TopColor = Js.As<string>(value); return true;
                case "faceColor": one.FaceColor = Js.As<string>(value); return true;
                default: return false;
            }
        }

        public override object Copy(object item)
        {
            WallSet one = (WallSet)item;
            return new WallSet { Layout = one.Layout, Key = one.Key, Name = one.Name, ImageUrl = one.ImageUrl, TileSize = one.TileSize, OriginX = one.OriginX, OriginY = one.OriginY, Columns = one.Columns, Rows = one.Rows, FrameCount = one.FrameCount, PreviewFrame = one.PreviewFrame, TopColor = one.TopColor, FaceColor = one.FaceColor };
        }
    }
}
