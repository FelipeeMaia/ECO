using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Eco
{
    [RequireComponent(typeof(UIDocument))]
    public class Hud : MonoBehaviour
    {
        GameLoop game;
        VisualElement pips, bossBar, bossFill, badgeRow, overlay, hurt;
        VisualElement known, knownRows, toast, barTop, barBottom, introRows;
        Label toastPhrase, introLead, introClose;
        SoundButton sound;
        StudioSplash splash;
        readonly List<HabitBadge> badges = new List<HabitBadge>();
        string knownShown;
        int readsShown = -1;
        float toastUntil, bars;
        Label objective, seed, announce, title, subtitle, report, prompt, debug;
        float shownHealth = -1, bossShown = 1, hurtAlpha, announceUntil;

        void Start()
        {
            game = GameLoop.Instance;
            Build(GetComponent<UIDocument>().rootVisualElement);
            game.StateChanged += Refresh;
            game.Player.Damaged += _ => hurtAlpha = 0.9f;
            game.EchoArrived += echo => echo.Announced += Announce;
            game.HabitRegistered += ShowToast;
            game.CinematicChanged += on => { if (on) ClearIntro(); };
            game.HabitShown += ShowIntro;
            Refresh(game.State);
        }

        void Build(VisualElement root)
        {
            root.style.color = Palette.Player;
            root.pickingMode = PickingMode.Ignore;

            hurt = Fill(root);
            hurt.style.borderTopWidth = hurt.style.borderBottomWidth = hurt.style.borderLeftWidth = hurt.style.borderRightWidth = 14;
            hurt.style.borderTopColor = hurt.style.borderBottomColor = hurt.style.borderLeftColor = hurt.style.borderRightColor = Palette.Hostile;
            hurt.style.opacity = 0;

            pips = Box(root, 32, 28);
            pips.style.flexDirection = FlexDirection.Row;
            objective = Text(root, 22, FontStyle.Bold);
            Place(objective, null, 28);
            objective.style.left = objective.style.right = 0;
            objective.style.unityTextAlign = TextAnchor.UpperCenter;
            seed = Text(root, 15, FontStyle.Normal);
            seed.style.position = Position.Absolute;
            seed.style.right = 84;
            seed.style.top = 28;
            seed.style.opacity = 0.6f;

            bossBar = new VisualElement { pickingMode = PickingMode.Ignore };
            bossBar.style.position = Position.Absolute;
            bossBar.style.top = 24;
            bossBar.style.left = bossBar.style.right = Length.Percent(27);
            root.Add(bossBar);
            Label name = Text(bossBar, 24, FontStyle.Bold);
            name.text = "SEU ECO";
            name.style.color = Palette.Echo;
            name.style.unityTextAlign = TextAnchor.MiddleCenter;
            var track = new VisualElement();
            track.style.height = 12;
            track.style.backgroundColor = Palette.Shadow;
            bossBar.Add(track);
            bossFill = new VisualElement();
            bossFill.style.height = Length.Percent(100);
            bossFill.style.backgroundColor = Palette.Echo;
            track.Add(bossFill);
            badgeRow = new VisualElement { pickingMode = PickingMode.Ignore };
            badgeRow.style.flexDirection = FlexDirection.Row;
            badgeRow.style.justifyContent = Justify.Center;
            badgeRow.style.paddingTop = 14;
            badgeRow.style.paddingBottom = 8;
            badgeRow.style.backgroundColor = Palette.Shadow.WithAlpha(0.6f);
            bossBar.Add(badgeRow);

            BuildKnown(root);
            BuildToast(root);
            BuildIntro(root);

            announce = Text(root, 40, FontStyle.Bold);
            Place(announce, null, 225);
            announce.style.left = announce.style.right = 0;
            announce.style.unityTextAlign = TextAnchor.UpperCenter;
            announce.style.textShadow = new TextShadow { offset = new Vector2(0, 3), blurRadius = 6, color = Palette.Shadow };

            debug = Text(root, 16, FontStyle.Normal);
            Place(debug, 32, 90);
            debug.style.backgroundColor = Palette.Shadow.WithAlpha(0.85f);
            debug.style.paddingLeft = debug.style.paddingRight = 14;
            debug.style.paddingTop = debug.style.paddingBottom = 10;
            debug.style.display = DisplayStyle.None;

            overlay = Fill(root);
            overlay.style.backgroundColor = Palette.Shadow.WithAlpha(0.8f);
            overlay.style.alignItems = Align.Center;
            overlay.style.justifyContent = Justify.Center;
            title = Text(overlay, 110, FontStyle.Bold);
            title.style.letterSpacing = 24;
            subtitle = Text(overlay, 24, FontStyle.Normal);
            subtitle.style.marginBottom = 28;
            report = Text(overlay, 20, FontStyle.Normal);
            report.style.unityTextAlign = TextAnchor.MiddleCenter;
            report.style.whiteSpace = WhiteSpace.Normal;
            report.style.maxWidth = 760;
            report.style.marginBottom = 34;
            prompt = Text(overlay, 24, FontStyle.Bold);
            prompt.style.color = Palette.Accent;

            sound = new SoundButton(36);
            sound.style.right = 32;
            sound.style.top = 18;
            root.Add(sound);

            splash = StudioSplash.Create(game.config);
            if (splash != null) root.Add(splash);
        }

        void Refresh(RunState state)
        {
            overlay.style.display = state == RunState.Running ? DisplayStyle.None : DisplayStyle.Flex;
            title.style.color = state == RunState.Lost ? Palette.Hostile : state == RunState.Won ? Palette.Accent : Palette.Echo;
            switch (state)
            {
                case RunState.Ready:
                    title.text = "ECO";
                    subtitle.text = "A estação lembra de como você luta.";
                    report.text = "WASD move   |   Mouse mira e atira   |   Espaço esquiva\nP pausa   |   M liga ou desliga o som   |   Tab mostra o que a estação aprendeu";
                    prompt.text = "ENTER para começar";
                    break;
                case RunState.Won:
                    title.text = "SILÊNCIO";
                    subtitle.text = $"Você venceu a si mesmo em {Clock()}.";
                    report.text = "O próximo Eco vai lembrar que você:\n" + game.Current.Describe();
                    prompt.text = "ENTER para enfrentar o próximo Eco";
                    break;
                case RunState.Lost:
                    title.text = "GRAVADO";
                    subtitle.text = $"A estação guardou {Clock()} de você.";
                    report.text = game.Current.Reliable
                        ? "Seu Eco agora sabe que você:\n" + game.Current.Describe()
                        : "Foi rápido demais para aprender algo. O Eco anterior continua lá.";
                    prompt.text = "ENTER para tentar de novo";
                    break;
            }
        }

        string Clock() => $"{(int)game.RunTime / 60}:{(int)game.RunTime % 60:00}";

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (splash != null && !splash.Tick(dt))
            {
                splash.RemoveFromHierarchy();
                splash = null;
            }
            if (splash == null) sound.Tick();
            hurtAlpha = Mathf.MoveTowards(hurtAlpha, 0, dt * 1.4f);
            hurt.style.opacity = hurtAlpha;

            float health = game.Player ? Mathf.Max(0, game.Player.Health) : 0;
            if (!Mathf.Approximately(health, shownHealth)) DrawPips(shownHealth = health);

            Room room = game.station.Current;
            seed.text = $"estação {game.station.Seed}";
            objective.text = game.Paused ? "PAUSADO"
                : room.kind == RoomKind.Echo ? "Vença o seu Eco"
                : room.cleared ? "Siga para a próxima sala"
                : $"Sala {room.index} de {game.config.combatRooms}   |   Hostis: {game.EnemiesLeft}";

            bool boss = game.Echo && game.State == RunState.Running;
            bossBar.style.display = boss ? DisplayStyle.Flex : DisplayStyle.None;
            if (boss)
            {
                bossShown = Mathf.Lerp(bossShown, game.Echo.Health / game.Echo.maxHealth, 1 - Mathf.Exp(-10 * dt));
                bossFill.style.width = Length.Percent(bossShown * 100);
                TickBadges(dt);
            }
            else readsShown = -1;
            bossBar.style.opacity = game.Cinematic ? 0 : 1;
            TickKnown(!boss && game.State == RunState.Running);
            TickToast();
            TickIntro(dt);

            objective.style.display = boss ? DisplayStyle.None : DisplayStyle.Flex;
            float left = game.State == RunState.Running ? announceUntil - Time.time : 0;
            announce.style.opacity = Mathf.Clamp01(left * 3);
            announce.style.scale = new Scale(Vector2.one * (1 + Mathf.Clamp01(left - 1.45f) * 1.2f));

            if (Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame)
                debug.style.display = debug.resolvedStyle.display == DisplayStyle.None ? DisplayStyle.Flex : DisplayStyle.None;
            if (debug.resolvedStyle.display != DisplayStyle.None)
                debug.text = "ESTA PARTIDA\n" + game.Current.Describe() + "\n" + game.Current.Numbers()
                    + "\n\nMEMÓRIA DO ECO\n" + (game.Previous != null ? game.Previous.Describe() : "vazia: aprende ao vivo");
        }

        void Announce(string text, EchoBrain.Tone tone)
        {
            announce.text = text;
            announce.style.color = tone == EchoBrain.Tone.Good ? Palette.Accent : tone == EchoBrain.Tone.Bad ? Palette.Hostile : Palette.Echo;
            announceUntil = Time.time + 1.7f;
        }

        void TickBadges(float dt)
        {
            EchoBrain echo = game.EchoBrain;
            if (readsShown != echo.ReadsVersion)
            {
                readsShown = echo.ReadsVersion;
                badges.Clear();
                badgeRow.Clear();
                foreach (EchoBrain.Read read in echo.reads)
                {
                    var badge = new HabitBadge(read, game.config.beatsToBreakHabit);
                    badges.Add(badge);
                    badgeRow.Add(badge);
                }
            }
            foreach (HabitBadge badge in badges) badge.Tick(echo.Active == badge.read, dt);
        }

        // ---- Painel permanente: o que o Eco já sabe

        void BuildKnown(VisualElement root)
        {
            known = new VisualElement { pickingMode = PickingMode.Ignore };
            known.style.position = Position.Absolute;
            known.style.left = 32;
            known.style.bottom = 28;
            root.Add(known);
            Label heading = Text(known, 15, FontStyle.Bold);
            heading.text = "O ECO SABE QUE VOCÊ";
            heading.style.color = Palette.Echo;
            heading.style.marginBottom = 4;
            knownRows = new VisualElement { pickingMode = PickingMode.Ignore };
            known.Add(knownRows);
        }

        void TickKnown(bool visible)
        {
            known.style.display = visible && game.Known.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            string signature = "";
            foreach (HabitInfo h in game.Known) signature += h.phrase + "|";
            if (signature == knownShown) return;
            knownShown = signature;
            knownRows.Clear();
            foreach (HabitInfo h in game.Known) knownRows.Add(Row(h, 24, 17, Palette.Player));
        }

        static VisualElement Row(HabitInfo info, float iconSize, float textSize, Color textColor)
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            row.style.marginTop = row.style.marginBottom = 3;
            row.Add(new HabitIcon(info, iconSize, Palette.Echo));
            Label text = Text(row, textSize, FontStyle.Normal);
            text.text = info.phrase;
            text.style.color = textColor;
            text.style.marginLeft = 10;
            return row;
        }

        // ---- Aviso de hábito registrado

        void BuildToast(VisualElement root)
        {
            var line = new VisualElement { pickingMode = PickingMode.Ignore };
            line.style.position = Position.Absolute;
            line.style.left = line.style.right = 0;
            line.style.bottom = 110;
            line.style.alignItems = Align.Center;
            root.Add(line);
            toast = new VisualElement { pickingMode = PickingMode.Ignore };
            toast.style.flexDirection = FlexDirection.Row;
            toast.style.alignItems = Align.Center;
            toast.style.backgroundColor = Palette.Shadow.WithAlpha(0.88f);
            toast.style.borderLeftWidth = 5;
            toast.style.borderLeftColor = Palette.Echo;
            toast.style.paddingLeft = toast.style.paddingRight = 20;
            toast.style.paddingTop = toast.style.paddingBottom = 10;
            toast.style.opacity = 0;
            line.Add(toast);
        }

        void ShowToast(HabitInfo info)
        {
            toast.Clear();
            toast.Add(new HabitIcon(info, 42, Palette.Echo));
            var words = new VisualElement { pickingMode = PickingMode.Ignore };
            words.style.marginLeft = 16;
            toast.Add(words);
            Label heading = Text(words, 16, FontStyle.Bold);
            heading.text = "HÁBITO REGISTRADO";
            heading.style.color = Palette.Echo;
            toastPhrase = Text(words, 24, FontStyle.Bold);
            toastPhrase.text = "Você " + info.phrase;
            toastUntil = Time.time + 2.8f;
        }

        void TickToast()
        {
            float left = game.State == RunState.Running && !game.Cinematic ? toastUntil - Time.time : 0;
            toast.style.opacity = Mathf.Clamp01(left * 3);
            toast.style.translate = new Translate(0, Mathf.Clamp01(left - 2.55f) * 160);
        }

        // ---- Apresentação do Eco

        void BuildIntro(VisualElement root)
        {
            barTop = Band(root);
            barTop.style.top = 0;
            barBottom = Band(root);
            barBottom.style.bottom = 0;
            barTop.style.alignItems = barBottom.style.alignItems = Align.Center;
            barTop.style.justifyContent = barBottom.style.justifyContent = Justify.Center;
            introLead = Text(barTop, 34, FontStyle.Bold);
            introLead.style.color = Palette.Echo;
            introRows = new VisualElement { pickingMode = PickingMode.Ignore };
            introRows.style.flexDirection = FlexDirection.Row;
            barBottom.Add(introRows);
            introClose = Text(barBottom, 28, FontStyle.Bold);
            introClose.style.color = Palette.Accent;
            Label skip = Text(barBottom, 14, FontStyle.Normal);
            skip.text = "ESPAÇO para pular";
            skip.style.position = Position.Absolute;
            skip.style.right = 24;
            skip.style.bottom = 12;
            skip.style.opacity = 0.6f;

            VisualElement Band(VisualElement parent)
            {
                var band = new VisualElement { pickingMode = PickingMode.Ignore };
                band.style.position = Position.Absolute;
                band.style.left = band.style.right = 0;
                band.style.height = 0;
                band.style.overflow = Overflow.Hidden;
                band.style.backgroundColor = Palette.Shadow;
                parent.Add(band);
                return band;
            }
        }

        void ClearIntro()
        {
            introLead.text = "ELE SABE QUE VOCÊ...";
            introClose.text = "";
            introRows.Clear();
        }

        void ShowIntro(HabitInfo info)
        {
            if (info == null)
            {
                introLead.text = "ELE LUTA COMO VOCÊ";
                introClose.text = "Deixe de ser você.";
                return;
            }
            VisualElement row = Row(info, 40, 24, Palette.Player);
            row.style.marginLeft = row.style.marginRight = 24;
            introRows.Add(row);
        }

        void TickIntro(float dt)
        {
            bars = Mathf.MoveTowards(bars, game.Cinematic ? 1 : 0, dt * 3.5f);
            float eased = bars * bars * (3 - 2 * bars);
            barTop.style.height = eased * 110;
            barBottom.style.height = eased * 150;
        }
        void DrawPips(float health)
        {
            pips.Clear();
            for (int i = 0; i < game.config.playerHealth; i++)
            {
                var pip = new VisualElement();
                pip.style.width = 26;
                pip.style.height = 14;
                pip.style.marginRight = 6;
                pip.style.backgroundColor = i < health ? Palette.Accent : Palette.Wall;
                pips.Add(pip);
            }
        }

        static VisualElement Fill(VisualElement parent)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            e.style.position = Position.Absolute;
            e.style.left = e.style.right = e.style.top = e.style.bottom = 0;
            parent.Add(e);
            return e;
        }

        static VisualElement Box(VisualElement parent, float left, float top)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            parent.Add(e);
            Place(e, left, top);
            return e;
        }

        static void Place(VisualElement e, float? left, float top)
        {
            e.style.position = Position.Absolute;
            if (left.HasValue) e.style.left = left.Value;
            e.style.top = top;
        }

        static Label Text(VisualElement parent, float size, FontStyle weight)
        {
            var l = new Label { pickingMode = PickingMode.Ignore };
            l.style.fontSize = size;
            l.style.unityFontStyleAndWeight = weight;
            parent.Add(l);
            return l;
        }
    }
}