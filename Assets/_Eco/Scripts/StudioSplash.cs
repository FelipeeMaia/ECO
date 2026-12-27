using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UIElements;

namespace Eco
{
    /// Abertura do estúdio antes do título. Aparece uma vez por execução e dá para pular.
    public class StudioSplash : VisualElement
    {
        const float FadeIn = 0.4f;
        const float NameDelay = 0.3f;
        const float Hold = 1.9f;
        const float LogoOut = 0.25f;
        const float FadeOut = 0.35f;
        static readonly Color Ink = new Color32(0x1F, 0x24, 0x30, 0xFF);
        static bool shown;

        /// Enquanto aparece, a tecla que pula a abertura não pode começar a partida.
        public static bool Showing { get; private set; }

        readonly Image robot, studio;
        float time;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => shown = Showing = false;

        /// Nulo se já apareceu ou se faltam as imagens.
        public static StudioSplash Create(EcoConfig config)
        {
            if (shown || !config.studioRobot || !config.studioName) return null;
            return new StudioSplash(config);
        }

        StudioSplash(EcoConfig config)
        {
            shown = Showing = true;
            pickingMode = PickingMode.Ignore;
            style.position = Position.Absolute;
            style.left = style.right = style.top = style.bottom = 0;
            style.backgroundColor = Ink;
            style.alignItems = Align.Center;
            style.justifyContent = Justify.Center;
            robot = Picture(config.studioRobot, 330);
            studio = Picture(config.studioName, 640);
            studio.style.marginTop = 44;
        }

        /// Falso quando termina e pode sair da tela.
        public bool Tick(float dt)
        {
            // A abertura da própria Unity ainda pode estar por cima.
            if (!SplashScreen.isFinished) return true;
            // O primeiro quadro depois do carregamento é longo e comeria a animação.
            time += Mathf.Min(dt, 0.05f);
            if (time < Hold && Skipped()) time = Hold;

            // O logo some antes do fundo, para nunca se misturar com o título.
            float logo = 1 - Ease((time - Hold) / LogoOut);
            float robotIn = Ease(time / FadeIn);
            float nameIn = Ease((time - NameDelay) / FadeIn);
            robot.style.opacity = robotIn * logo;
            robot.style.scale = new Scale(Vector2.one * Mathf.Lerp(0.9f, 1, robotIn));
            studio.style.opacity = nameIn * logo;
            studio.style.translate = new Translate(0, (1 - nameIn) * 16);
            style.opacity = 1 - Ease((time - Hold - LogoOut) / FadeOut);

            Showing = time < Hold + LogoOut + FadeOut;
            return Showing;
        }

        static bool Skipped() =>
            (Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
            || (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            || (Gamepad.current != null && (Gamepad.current.buttonSouth.wasPressedThisFrame || Gamepad.current.startButton.wasPressedThisFrame));

        static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3 - 2 * t);
        }

        Image Picture(Texture2D texture, float width)
        {
            var image = new Image { image = texture, scaleMode = ScaleMode.ScaleToFit, pickingMode = PickingMode.Ignore };
            image.style.width = width;
            image.style.height = width * texture.height / texture.width;
            image.style.flexShrink = 0;
            image.style.opacity = 0;
            Add(image);
            return image;
        }
    }
}
