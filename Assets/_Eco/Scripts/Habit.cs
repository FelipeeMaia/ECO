using System.Collections.Generic;
using UnityEngine;

namespace Eco
{
    public enum Habit { DodgeSide, EarlyDodge, RetreatWhenHurt, Cover, Circling, FarRange, CloseRange, TriggerHappy }

    /// Um hábito pronto para mostrar: frase e direção do ícone.
    public class HabitInfo
    {
        public Habit habit;
        public string phrase;
        /// Graus, para hábitos com lado (0 = para a frente, 90 = direita).
        public float turn;
        public bool mirrored;

        public HabitInfo(PlayerProfile p, Habit h)
        {
            habit = h;
            phrase = Habits.Phrase(p, h);
            mirrored = h == Habit.Circling && p.StrafeBias < 0;
            if (h != Habit.DodgeSide) return;
            switch (p.FavoriteDodge)
            {
                case DodgeSide.Left: turn = 270; break;
                case DodgeSide.Right: turn = 90; break;
                case DodgeSide.Back: turn = 180; break;
            }
        }
    }

    /// Transforma números do perfil em hábitos que o Eco explora e o jogador consegue reconhecer.
    public static class Habits
    {
        const float Threshold = 0.2f;
        const float MinimumTime = 4f;

        public static float Strength(PlayerProfile p, Habit habit)
        {
            if (p.combatTime < MinimumTime) return 0;
            switch (habit)
            {
                case Habit.DodgeSide:
                    return p.DodgeCount < 4 ? 0 : (p.dodges[(int)p.FavoriteDodge] / p.DodgeCount - 0.3f) / 0.4f;
                case Habit.EarlyDodge:
                    return p.timedDodges < 4 ? 0 : (p.earlyDodges / p.timedDodges - 0.25f) / 0.5f;
                case Habit.RetreatWhenHurt:
                    return p.hurts < 2 ? 0 : (p.retreats / p.hurts - 0.3f) / 0.5f;
                case Habit.Cover:
                    return (p.coverTime / p.combatTime - 0.08f) / 0.3f;
                case Habit.Circling:
                    return (Mathf.Abs(p.StrafeBias) - 0.1f) / 0.5f;
                case Habit.FarRange:
                    return p.PreferredDistance >= 6.5f ? 0.3f + (p.PreferredDistance - 6.5f) / 6f : 0;
                case Habit.CloseRange:
                    return p.PreferredDistance < 6.5f ? 0.3f + (6.5f - p.PreferredDistance) / 5f : 0;
                default:
                    return (p.FireUptime - 0.4f) / 0.45f;
            }
        }

        /// Os hábitos mais fortes, do mais marcante para o menos.
        public static List<Habit> Strongest(PlayerProfile p, int count)
        {
            var found = new List<Habit>();
            foreach (Habit h in System.Enum.GetValues(typeof(Habit)))
                if (Strength(p, h) >= Threshold) found.Add(h);
            found.Sort((a, b) => Strength(p, b).CompareTo(Strength(p, a)));
            if (found.Count > count) found.RemoveRange(count, found.Count - count);
            return found;
        }

        public static string Phrase(PlayerProfile p, Habit habit)
        {
            switch (habit)
            {
                case Habit.DodgeSide: return "esquiva " + SideName(p.FavoriteDodge);
                case Habit.EarlyDodge: return "esquiva antes da hora";
                case Habit.RetreatWhenHurt: return "recua quando apanha";
                case Habit.Cover: return "se esconde";
                case Habit.Circling: return "circula para a " + (p.StrafeBias < 0 ? "esquerda" : "direita");
                case Habit.FarRange: return "luta de longe";
                case Habit.CloseRange: return "luta de perto";
                default: return "não solta o gatilho";
            }
        }

        static string SideName(DodgeSide side)
        {
            switch (side)
            {
                case DodgeSide.Left: return "para a esquerda";
                case DodgeSide.Right: return "para a direita";
                case DodgeSide.Back: return "para trás";
                default: return "para a frente";
            }
        }
    }
}