using UnityEngine;
using UnityEngine.UIElements;

namespace Eco
{
    /// Ícone vetorial de um hábito, desenhado em código.
    public class HabitIcon : VisualElement
    {
        readonly HabitInfo info;
        Color color;
        float scale;
        Vector2 center;
        Painter2D pen;

        public HabitIcon(HabitInfo info, float size, Color color)
        {
            this.info = info;
            this.color = color;
            pickingMode = PickingMode.Ignore;
            style.width = style.height = size;
            style.flexShrink = 0;
            generateVisualContent += Draw;
        }

        public void SetColor(Color value)
        {
            if (value == color) return;
            color = value;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            pen = context.painter2D;
            scale = contentRect.width * 0.5f;
            center = contentRect.center;
            pen.strokeColor = pen.fillColor = color;
            pen.lineWidth = scale * 0.17f;
            pen.lineCap = LineCap.Round;
            pen.lineJoin = LineJoin.Round;
            switch (info.habit)
            {
                case Habit.DodgeSide:
                    Arrow(0, 0.7f, 0, -0.7f);
                    break;
                case Habit.EarlyDodge:
                    Circle(0, 0, 0.72f, false);
                    Line(0, 0, 0, -0.45f);
                    Line(0, 0, 0.3f, 0.12f);
                    break;
                case Habit.RetreatWhenHurt:
                    Line(-0.6f, -0.65f, 0.6f, -0.65f);
                    Arrow(0, -0.3f, 0, 0.75f);
                    break;
                case Habit.Cover:
                    Line(-0.7f, 0.65f, -0.7f, -0.05f);
                    Line(-0.7f, -0.05f, 0.7f, -0.05f);
                    Line(0.7f, -0.05f, 0.7f, 0.65f);
                    Circle(0, -0.45f, 0.25f, true);
                    break;
                case Habit.Circling:
                    Curve();
                    Circle(0, 0, 0.16f, true);
                    break;
                case Habit.FarRange:
                    Circle(-0.75f, 0, 0.18f, true);
                    Circle(0.75f, 0, 0.18f, true);
                    Line(-0.32f, 0, -0.12f, 0);
                    Line(0.12f, 0, 0.32f, 0);
                    break;
                case Habit.CloseRange:
                    Circle(-0.24f, 0, 0.2f, true);
                    Circle(0.24f, 0, 0.2f, true);
                    Line(-0.85f, -0.35f, -0.85f, 0.35f);
                    Line(0.85f, -0.35f, 0.85f, 0.35f);
                    break;
                default:
                    for (int i = -1; i <= 1; i++) Line(-0.55f + 0.2f * (i + 1), i * 0.48f, 0.35f + 0.2f * (i + 1), i * 0.48f);
                    break;
            }
        }

        Vector2 Point(float x, float y)
        {
            if (info.mirrored) x = -x;
            float a = info.turn * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            return center + new Vector2(x * cos - y * sin, x * sin + y * cos) * scale;
        }

        void Line(float x0, float y0, float x1, float y1)
        {
            pen.BeginPath();
            pen.MoveTo(Point(x0, y0));
            pen.LineTo(Point(x1, y1));
            pen.Stroke();
        }

        void Arrow(float x0, float y0, float x1, float y1)
        {
            Line(x0, y0, x1, y1);
            Vector2 back = new Vector2(x0 - x1, y0 - y1).normalized * 0.45f;
            var side = new Vector2(-back.y, back.x);
            pen.BeginPath();
            pen.MoveTo(Point(x1 + back.x + side.x, y1 + back.y + side.y));
            pen.LineTo(Point(x1, y1));
            pen.LineTo(Point(x1 + back.x - side.x, y1 + back.y - side.y));
            pen.Stroke();
        }

        void Circle(float x, float y, float radius, bool filled)
        {
            pen.BeginPath();
            for (int i = 0; i <= 20; i++)
            {
                float a = i / 20f * Mathf.PI * 2;
                Vector2 p = Point(x + Mathf.Cos(a) * radius, y + Mathf.Sin(a) * radius);
                if (i == 0) pen.MoveTo(p);
                else pen.LineTo(p);
            }
            pen.ClosePath();
            if (filled) pen.Fill();
            else pen.Stroke();
        }

        /// Três quartos de volta, com ponta de seta no fim.
        void Curve()
        {
            const float radius = 0.68f;
            pen.BeginPath();
            for (int i = 0; i <= 20; i++)
            {
                float a = Mathf.Lerp(-200, 60, i / 20f) * Mathf.Deg2Rad;
                Vector2 p = Point(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius);
                if (i == 0) pen.MoveTo(p);
                else pen.LineTo(p);
            }
            pen.Stroke();
            float end = 60 * Mathf.Deg2Rad;
            var tip = new Vector2(Mathf.Cos(end), Mathf.Sin(end)) * radius;
            pen.BeginPath();
            pen.MoveTo(Point(tip.x + 0.42f, tip.y - 0.1f));
            pen.LineTo(Point(tip.x, tip.y));
            pen.LineTo(Point(tip.x + 0.02f, tip.y - 0.44f));
            pen.Stroke();
        }
    }
}