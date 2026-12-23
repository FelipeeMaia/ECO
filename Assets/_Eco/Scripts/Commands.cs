using UnityEngine;

namespace Eco
{
    /// Jogador, inimigos e Eco agem pela mesma interface: um cérebro emite comandos, o Actor executa.
    public interface ICommand
    {
        void Execute(Actor actor);
    }

    public readonly struct MoveCommand : ICommand
    {
        readonly Vector3 direction;
        public MoveCommand(Vector3 direction) => this.direction = direction;
        public void Execute(Actor actor) => actor.SetMove(direction);
    }

    public readonly struct AimCommand : ICommand
    {
        readonly Vector3 direction;
        public AimCommand(Vector3 direction) => this.direction = direction;
        public void Execute(Actor actor) => actor.SetFacing(direction);
    }

    public readonly struct FireCommand : ICommand
    {
        public void Execute(Actor actor) => actor.TryFire();
    }

    public readonly struct DashCommand : ICommand
    {
        readonly Vector3 direction;
        public DashCommand(Vector3 direction) => this.direction = direction;
        public void Execute(Actor actor) => actor.TryDash(direction);
    }
}