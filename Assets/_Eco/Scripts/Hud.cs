using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Eco
{
    [RequireComponent(typeof(UIDocument))]
    public class Hud : MonoBehaviour
    {
        GameLoop game;
        VisualElement pips, bossBar, bossFill, overlay, hurt;
        Label objective, seed, habits, announce, title, subtitle, report, prompt, debug;
        float shownHealth = -1, bossShown = 1, hurtAlpha, announceUntil;

        void Start()
        {
            game = GameLoop.Instance;
            Build(GetComponent<UIDocument>().rootVisualElement);
            game.StateChanged += Refresh;
            game.Player.Damaged += _ => hurtAlpha = 0.9f;
            game.EchoArrived += echo => echo.Announced += Announce;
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
            seed.style.right = 32;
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
            habits = Text(bossBar, 21, FontStyle.Normal);
            habits.style.unityTextAlign = TextAnchor.MiddleCenter;
            habits.style.marginTop = 4;

            announce = Text(root, 40, FontStyle.Bold);
            Place(announce, null, 150);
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
                    report.text = "WASD move   |   Mouse mira e atira   |   Espaço esquiva\nEsc pausa   |   Tab mostra o que a estação aprendeu";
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
                habits.text = HabitList();
            }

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

        void Announce(string text, bool good)
        {
            announce.text = text;
            announce.style.color = good ? Palette.Accent : Palette.Echo;
            announceUntil = Time.time + 1.7f;
        }

        string HabitList()
        {
            var line = new System.Text.StringBuilder();
            foreach (EchoBrain.Read r in game.EchoBrain.reads)
            {
                if (line.Length > 0) line.Append("   |   ");
                line.Append(r.broken ? $"<s><alpha=#66>{r.phrase}</s><alpha=#FF>" : r.phrase);
            }
            return line.ToString();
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