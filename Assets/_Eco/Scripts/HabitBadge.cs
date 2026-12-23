using UnityEngine;
using UnityEngine.UIElements;

namespace Eco
{
    /// Hábito na barra do Eco: ícone, frase e uma corrente que perde um elo a cada resistência.
    public class HabitBadge : VisualElement
    {
        public readonly EchoBrain.Read read;

        readonly HabitIcon icon;
        readonly Label phrase;
        readonly Link[] links;
        int shown;
        float punch, highlight;

        public HabitBadge(EchoBrain.Read read, int linkCount)
        {
            this.read = read;
            pickingMode = PickingMode.Ignore;
            style.alignItems = Align.Center;
            style.width = 235;

            icon = new HabitIcon(read, 40, Palette.Echo);
            Add(icon);
            var chain = new VisualElement { pickingMode = PickingMode.Ignore };
            chain.style.flexDirection = FlexDirection.Row;
            chain.style.marginTop = 5;
            Add(chain);
            links = new Link[linkCount];
            for (int i = 0; i < linkCount; i++) chain.Add(links[i] = new Link());
            phrase = new Label(read.phrase) { pickingMode = PickingMode.Ignore };
            phrase.style.fontSize = 19;
            phrase.style.marginTop = 2;
            Add(phrase);
        }

        public void Tick(bool active, float dt)
        {
            for (; shown < read.beaten && shown < links.Length; shown++)
            {
                links[shown].Snap();
                punch = 1;
            }
            foreach (Link link in links) link.Tick(dt);
            punch = Mathf.MoveTowards(punch, 0, dt * 2.5f);
            highlight = Mathf.MoveTowards(highlight, active ? 1 : 0, dt * 5);

            style.scale = new Scale(Vector2.one * (1 + punch * 0.3f + highlight * 0.16f));
            style.opacity = read.broken ? Mathf.Max(0.45f, punch) : Mathf.Lerp(0.8f, 1, highlight);
            icon.SetColor(read.broken ? Palette.Accent : Color.Lerp(Palette.Echo, Color.white, punch));
            phrase.style.color = read.broken ? Palette.Accent : Color.Lerp(Palette.Player, Palette.Echo, highlight);
            if (read.broken) phrase.text = $"<s>{read.phrase}</s>";
        }

        class Link : VisualElement
        {
            float gap;
            bool snapped;

            public Link()
            {
                pickingMode = PickingMode.Ignore;
                style.width = 42;
                style.height = 22;
                style.marginLeft = style.marginRight = -2;
                generateVisualContent += Draw;
            }

            public void Snap() => snapped = true;

            public void Tick(float dt)
            {
                if (!snapped || gap >= 1) return;
                gap = Mathf.MoveTowards(gap, 1, dt * 6);
                MarkDirtyRepaint();
            }

            void Draw(MeshGenerationContext context)
            {
                Painter2D pen = context.painter2D;
                pen.lineWidth = 4.5f;
                pen.lineCap = LineCap.Round;
                pen.strokeColor = Color.Lerp(Palette.Echo, Palette.Accent, gap);
                Vector2 c = contentRect.center;
                float open = gap * 42;
                Half(-90 + open, 90 - open, gap * 5);
                Half(90 + open, 270 - open, -gap * 5);

                void Half(float from, float to, float shift)
                {
                    pen.BeginPath();
                    for (int i = 0; i <= 12; i++)
                    {
                        float a = Mathf.Lerp(from, to, i / 12f) * Mathf.Deg2Rad;
                        var p = new Vector2(c.x + Mathf.Cos(a) * 16 + shift, c.y + Mathf.Sin(a) * 8);
                        if (i == 0) pen.MoveTo(p);
                        else pen.LineTo(p);
                    }
                    pen.Stroke();
                }
            }
        }
    }
}