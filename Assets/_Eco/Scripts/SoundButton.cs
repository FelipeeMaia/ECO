using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Eco
{
    /// Liga e desliga todo o som, por clique ou pela tecla M. A escolha fica salva.
    public class SoundButton : VisualElement
    {
        const string Key = "eco.muted";

        /// Com o cursor em cima do botão, o clique não pode virar tiro.
        public static bool Hovered { get; private set; }

        bool muted;

        public SoundButton(float size)
        {
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.width = style.height = size;
            generateVisualContent += Draw;
            Hovered = false;
            Set(PlayerPrefs.GetInt(Key, 0) == 1);
        }

        public void Tick()
        {
            Mouse mouse = Mouse.current;
            Hovered = false;
            if (mouse != null && panel != null)
            {
                Vector2 screen = mouse.position.ReadValue();
                screen.y = Screen.height - screen.y;
                Vector2 point = RuntimePanelUtils.ScreenToPanel(panel, screen);
                Rect area = worldBound;
                Hovered = point.x >= area.xMin - 8 && point.x <= area.xMax + 8 && point.y >= area.yMin - 8 && point.y <= area.yMax + 8;
            }
            style.opacity = Hovered ? 1 : 0.65f;

            bool clicked = Hovered && mouse.leftButton.wasPressedThisFrame;
            bool key = Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame;
            if (!clicked && !key) return;
            Set(!muted);
            PlayerPrefs.SetInt(Key, muted ? 1 : 0);
            PlayerPrefs.Save();
        }

        void Set(bool value)
        {
            muted = value;
            AudioListener.volume = muted ? 0 : 1;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext context)
        {
            Painter2D pen = context.painter2D;
            float s = contentRect.width;
            pen.fillColor = pen.strokeColor = muted ? Palette.Hostile : Palette.Player;
            pen.lineWidth = s * 0.08f;
            pen.lineCap = LineCap.Round;

            pen.BeginPath();
            pen.MoveTo(new Vector2(0.08f, 0.36f) * s);
            pen.LineTo(new Vector2(0.26f, 0.36f) * s);
            pen.LineTo(new Vector2(0.5f, 0.14f) * s);
            pen.LineTo(new Vector2(0.5f, 0.86f) * s);
            pen.LineTo(new Vector2(0.26f, 0.64f) * s);
            pen.LineTo(new Vector2(0.08f, 0.64f) * s);
            pen.ClosePath();
            pen.Fill();

            if (muted)
            {
                Stroke(new Vector2(0.66f, 0.38f), new Vector2(0.9f, 0.62f));
                Stroke(new Vector2(0.9f, 0.38f), new Vector2(0.66f, 0.62f));
                return;
            }
            for (int i = 0; i < 2; i++)
            {
                pen.BeginPath();
                pen.Arc(new Vector2(0.5f, 0.5f) * s, (0.2f + i * 0.17f) * s, -45, 45);
                pen.Stroke();
            }

            void Stroke(Vector2 from, Vector2 to)
            {
                pen.BeginPath();
                pen.MoveTo(from * s);
                pen.LineTo(to * s);
                pen.Stroke();
            }
        }
    }
}
