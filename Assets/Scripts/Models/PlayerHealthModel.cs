using System;
using System.Collections.Generic;

namespace CatchAndDecorate.Models
{
    public sealed class PlayerHealthModel
    {
        public int MaxHP { get; }
        public int HP { get; private set; }
        public int Attempts { get; private set; }
        public float Immunity { get; private set; }
        public float Stun { get; private set; }
        public bool Defeated => HP == 0;
        public bool GameOver => Defeated && Attempts == 0;
        readonly int initialAttempts;

        public PlayerHealthModel(int hp, int attempts)
        {
            HP = MaxHP = Math.Max(1, hp);
            Attempts = initialAttempts = Math.Max(1, attempts);
        }

        public bool Hit(int damage, float immunity, float stun)
        {
            if (damage <= 0 || Defeated || Immunity > 0) return false;
            HP = Math.Max(0, HP - damage);
            Immunity = immunity;
            Stun = stun;
            if (Defeated) Attempts--;
            return true;
        }

        public bool Heal(int amount)
        {
            if (Defeated || amount <= 0) return false;
            HP += Math.Min(amount, MaxHP - HP);
            return true;
        }

        public void Tick(float dt)
        {
            Immunity = Math.Max(0, Immunity - dt);
            Stun = Math.Max(0, Stun - dt);
        }

        public void Resume()
        {
            if (!Defeated) return;
            if (GameOver) Attempts = initialAttempts;
            HP = MaxHP;
            Stun = Immunity = 0;
        }
    }

    public sealed class RunProgress
    {
        public HashSet<string> DefeatedBosses { get; } = new();
        public HashSet<string> Abilities { get; } = new();

        public void Reset()
        {
            DefeatedBosses.Clear();
            Abilities.Clear();
        }
    }
}
