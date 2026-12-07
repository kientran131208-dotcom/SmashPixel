using UnityEngine;

namespace SmashPixel
{
    public enum FighterAction { None, Attack, Strong, Special, Recovery, Dodge, Grab }

    public readonly struct FighterDecision
    {
        public readonly float Move;
        public readonly bool Jump, Shield;
        public readonly int Facing;
        public readonly FighterAction Action;
        public readonly float SpecialHoldSeconds;
        public readonly LinkMove LinkMove;
        public readonly MarioMove MarioMove;
        public FighterDecision(float move, bool jump, bool shield, int facing, FighterAction action, float specialHoldSeconds = 0, LinkMove linkMove = LinkMove.None, MarioMove marioMove = MarioMove.None)
        {
            Move = Mathf.Clamp(move, -1, 1);
            Jump = jump;
            Shield = shield;
            Facing = facing;
            Action = action;
            SpecialHoldSeconds = Mathf.Max(0, specialHoldSeconds);
            LinkMove = linkMove;
            MarioMove = marioMove;
        }
    }

    // Policies supply decisions through the same motor and combat entry points as the player.
    public sealed class FighterAgentControl : FighterInputSource
    {
        private FighterCombat combat;
        private FighterDefense defense;
        public FighterDecision LastDecision { get; private set; }
        private float move;
        private bool jump, jumpHeld;
        private void Awake()
        {
            combat = GetComponent<FighterCombat>();
            defense = GetComponent<FighterDefense>();
        }
        public void Apply(FighterDecision decision)
        {
            LastDecision = decision;
            move = decision.Move;
            jump |= decision.Jump && !jumpHeld;
            jumpHeld = decision.Jump;
            defense.SetShield(decision.Shield);
            combat.Face(decision.Facing);
            if (decision.LinkMove != LinkMove.None && combat.LinkSkills != null)
            { combat.LinkSkills.TryMove(decision.LinkMove); return; }
            if (decision.MarioMove != MarioMove.None && combat.MarioSkills != null && combat.MarioSkills.Available)
            { combat.MarioSkills.TryMove(decision.MarioMove); return; }
            switch (decision.Action)
            {
                case FighterAction.Attack: combat.TryAttack(); break;
                case FighterAction.Strong: combat.TryStrongAttack(); break;
                case FighterAction.Special: combat.TrySpecialAttack(decision.SpecialHoldSeconds); break;
                case FighterAction.Recovery: combat.TryRecovery(); break;
                case FighterAction.Dodge: defense.TryDodge(Mathf.RoundToInt(move)); break;
                case FighterAction.Grab:
                    if (combat.CharacterIndex == 1) combat.LinkSkills?.TryGrab();
                    else combat.MarioSkills?.TryGrab();
                    break;
            }
        }
        public override FighterCommand ConsumeCommand()
        {
            var command = new FighterCommand(move, jump);
            jump = false;
            return command;
        }
        public void Clear()
        {
            LastDecision = default;
            move = 0;
            jump = jumpHeld = false;
            if (defense != null) defense.SetShield(false);
        }
        private void OnDisable() => Clear();
    }
}
