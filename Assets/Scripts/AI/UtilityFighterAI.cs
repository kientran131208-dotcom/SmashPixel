using UnityEngine;

namespace SmashPixel
{
    public enum FighterAIState { Waiting, Approach, Attack, Defend, Recover }

    [RequireComponent(typeof(FighterAgentControl))]
    public sealed class UtilityFighterAI : MonoBehaviour
    {
        [SerializeField] private FighterCombat opponent;
        [SerializeField] private Collider2D stage;
        [SerializeField] private float reactionSeconds = .18f;
        private FighterCombat combat;
        private FighterDefense defense;
        private FighterMotor motor;
        private FighterAgentControl control;
        private float nextDecision, nextSpecial, nextGrab;
        private bool grabPlanned;
        private int plannedPummels;
        public float GrabRetryRemaining => Mathf.Max(0, nextGrab - Time.time);
        private CapsuleCollider2D shape;
        private FighterProjectile trackedProjectile;
        private float threatSeenAt;
        private const float ProjectileReaction = .04f;
        public FighterAIState State { get; private set; }
        public FighterCombat Opponent => opponent;
        public Collider2D Stage => stage;
        public float DecisionRemaining => Mathf.Max(0, nextDecision - Time.time);
        public float SpecialRemaining => Mathf.Max(0, nextSpecial - Time.time);
        public float ReactionRemaining => trackedProjectile != null ? Mathf.Max(0, ProjectileReaction - (Time.time - threatSeenAt)) : 0;
        public FighterProjectile Threat => trackedProjectile;
        public float ThreatImpactSeconds { get; private set; } = float.PositiveInfinity;
        public Vector2 ThreatPoint { get; private set; }
        public string DecisionReason { get; private set; } = "Chờ bắt đầu";
        public bool HasUtilityScores { get; private set; }
        public float AttackScore { get; private set; }
        public float StrongScore { get; private set; }
        public float SpecialScore { get; private set; }
        public float GrabScore { get; private set; }
        private void ApplyDecision(FighterDecision decision, string reason)
        {
            DecisionReason = reason;
            control.Apply(decision);
        }

        public void Configure(FighterCombat target, Collider2D floor)
        {
            opponent = target;
            stage = floor;
        }
        private void Awake()
        {
            combat = GetComponent<FighterCombat>();
            defense = GetComponent<FighterDefense>();
            motor = GetComponent<FighterMotor>();
            control = GetComponent<FighterAgentControl>();
        }
        private void OnEnable()
        {
            shape = GetComponent<CapsuleCollider2D>();
            trackedProjectile = null; ThreatImpactSeconds = float.PositiveInfinity; HasUtilityScores = false;
            DecisionReason = "Chờ bắt đầu"; grabPlanned = false;
            nextDecision = Time.time + .3f;
            nextSpecial = nextGrab = 0;
            motor.Respawned += ResetDecision;
        }
        private void OnDisable()
        {
            motor.Respawned -= ResetDecision;
            control.Clear();
        }
        private void ResetDecision()
        {
            control.Clear(); trackedProjectile = null; grabPlanned = false; nextGrab = 0;
            ThreatImpactSeconds = float.PositiveInfinity; HasUtilityScores = false;
            DecisionReason = "Chờ sau hồi sinh";
            State = FighterAIState.Waiting;
            nextDecision = Time.time + FighterDefense.DodgeDuration;
        }
        private void Update()
        {
            if (opponent == null || stage == null || combat.RoundLocked || combat.EntrancePlaying)
            {
                control.Clear();
                return;
            }
            if (RespondToProjectile()) return;
            if (Time.time < nextDecision) return;
            nextDecision = Time.time + reactionSeconds + Random.Range(0, .05f);
            Decide();
        }

        private bool RespondToProjectile()
        {
            ThreatImpactSeconds = float.PositiveInfinity;
            if (defense.Dodging) return true;
            if (!motor.Grounded || combat.Attacking || combat.Stunned || defense.ShieldBroken)
            {
                trackedProjectile = null;
                return false;
            }
            FighterProjectile incoming = null;
            float impact = .45f;
            foreach (var shot in FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None))
            {
                if (shot.Owner == combat) continue;
                float dx = shot.transform.position.x - transform.position.x;
                if (dx * shot.Velocity.x >= 0) continue;
                float closing = (motor.Velocity.x - shot.Velocity.x) * Mathf.Sign(dx);
                if (closing <= .01f) continue;
                float clearance = Mathf.Max(0, Mathf.Abs(dx) - shape.bounds.extents.x - .175f);
                float time = clearance / closing;
                float y = shot.PredictPosition(time).y;
                if (time > impact || y + .15f < shape.bounds.min.y || y - .15f > shape.bounds.max.y)
                    continue;
                incoming = shot;
                impact = time;
            }
            if (incoming == null) { trackedProjectile = null; return false; }
            State = FighterAIState.Defend; HasUtilityScores = false;
            ThreatImpactSeconds = impact; ThreatPoint = incoming.PredictPosition(impact);
            if (trackedProjectile != incoming)
            {
                trackedProjectile = incoming;
                threatSeenAt = Time.time;
            }
            if (Time.time - threatSeenAt < ProjectileReaction) { DecisionReason = "Phát hiện đạn: đang phản ứng"; return true; }

            float offset = incoming.transform.position.x - transform.position.x;
            int towardShot = offset < 0 ? -1 : 1;
            float clearanceNow = Mathf.Max(0, Mathf.Abs(offset) - shape.bounds.extents.x - .175f);
            float rollImpact = clearanceNow / Mathf.Max(.01f, Mathf.Abs(incoming.Velocity.x - towardShot * FighterDefense.RollSpeed));
            float destination = transform.position.x + towardShot * FighterDefense.RollSpeed * FighterDefense.DodgeDuration;
            Bounds floor = stage.bounds;
            bool roomToRoll = destination >= floor.min.x + .65f && destination <= floor.max.x - .65f;
            var mario = combat.MarioSkills;
            if (incoming.IsArrow && impact >= .10f && impact <= .19f && mario != null && mario.Available &&
                mario.CapeCooldownRemaining <= 0 && combat.CanStartAction)
            {
                ApplyDecision(new FighterDecision(0, false, false, towardShot, FighterAction.None,
                    marioMove: MarioMove.Cape), "Tên đến gần: quật chăn phản lại");
                if (mario.Current == MarioMove.Cape)
                {
                    nextDecision = Time.time + mario.MoveRemaining;
                    trackedProjectile = null;
                    return true;
                }
            }
            if (defense.CanDodge && ((roomToRoll && rollImpact <= .18f) || impact <= .16f))
            {
                int roll = roomToRoll ? towardShot : 0;
                ApplyDecision(new FighterDecision(roll, false, false, towardShot, FighterAction.Dodge),
                    roll == 0 ? "Đạn sắp chạm: né tại chỗ" : "Đạn sắp chạm: lăn xuyên qua");
                nextDecision = Time.time + FighterDefense.DodgeDuration;
                trackedProjectile = null;
                return true;
            }
            // Wait for the invulnerability window to cover impact. Shield during dodge cooldown.
            ApplyDecision(new FighterDecision(0, false, !defense.CanDodge, towardShot, FighterAction.None),
                defense.CanDodge ? "Chờ đúng nhịp né đạn" : "Né đang hồi: dùng khiên");
            return true;
        }

        private bool ManageGrab()
        {
            var link = combat.LinkSkills; var mario = combat.MarioSkills;
            bool linkHolding = link != null && link.Available && link.Holding;
            bool marioHolding = mario != null && mario.Available && mario.Holding;
            if (!linkHolding && !marioHolding) { grabPlanned = false; return false; }
            State = FighterAIState.Attack; control.Clear();
            nextGrab = Mathf.Max(nextGrab, Time.time + .8f);
            Bounds floor = stage.bounds;
            float edgeDistance = Mathf.Min(Mathf.Abs(transform.position.x - floor.min.x), Mathf.Abs(floor.max.x - transform.position.x));
            if (!grabPlanned)
            {
                grabPlanned = true;
                plannedPummels = opponent.Damage >= 100 ? 0 : edgeDistance < 2 ? 1 : opponent.Damage >= 60 ? 1 : Random.value < .4f ? 4 : 2;
            }
            int hits = linkHolding ? link.PummelHits : mario.PummelHits;
            bool pummeling = linkHolding ? link.Current == LinkMove.Pummel : mario.Current == MarioMove.Pummel;
            if (pummeling) { DecisionReason = $"Đang pummel: {hits}/{plannedPummels}, chờ hết động tác"; return true; }
            float remaining = linkHolding ? link.HoldRemaining : mario.HoldRemaining;
            if (hits < plannedPummels && remaining > .8f && opponent.Damage < 100)
            {
                DecisionReason = $"Giữ đối thủ: pummel {hits + 1}/{plannedPummels} (1%)";
                if (linkHolding) link.TryPummel(); else mario.TryPummel();
            }
            else
            {
                Vector2 aim = edgeDistance < 2 ? new Vector2(transform.position.x < floor.center.x ? -1 : 1, 0) :
                    opponent.Damage >= 70 ? Vector2.up : Vector2.down;
                DecisionReason = edgeDistance < 2 ? "Gần mép: ném ra ngoài sân" : aim.y > 0 ? "Đối thủ % cao: ném lên" : "Ném xuống để nối đòn";
                if (linkHolding) link.TryThrow(aim); else mario.TryThrow(aim);
                grabPlanned = false;
            }
            return true;
        }

        public void Decide()
        {
            HasUtilityScores = false;
            if (opponent == null || stage == null || combat.RoundLocked || combat.Captured || combat.Stunned || combat.EntrancePlaying)
            {
                State = FighterAIState.Waiting; DecisionReason = "Chưa thể hành động"; control.Clear(); return;
            }
            defense.SetShield(false);
            if (ManageGrab()) return;
            if (combat.MarioSkills != null && combat.MarioSkills.CanQueueJab && Mathf.Abs(opponent.transform.position.x - transform.position.x) < 1.5f)
            { DecisionReason = "Trong tầm: nối jab"; combat.TryAttack(); State = FighterAIState.Attack; return; }
            if (combat.LinkSkills != null && combat.LinkSkills.HoldingBomb && combat.CanStartAction)
            {
                DecisionReason = "Đang cầm bom: ném về phía đối thủ";
                combat.LinkSkills.TryThrowBomb(new Vector2(opponent.transform.position.x < transform.position.x ? -1 : 1, 0));
                return;
            }
            if (combat.LinkSkills != null && combat.LinkSkills.CanQueueJab &&
                Mathf.Abs(opponent.transform.position.x - transform.position.x) < 1.75f)
            {
                DecisionReason = "Trong tầm: nối jab";
                combat.TryAttack(); State = FighterAIState.Attack; return;
            }
            if (combat.RoundLocked || (combat.Busy && !combat.CanStartRecovery) || combat.EntrancePlaying)
            {
                State = FighterAIState.Waiting;
                ApplyDecision(new FighterDecision(0, false, false, 0, FighterAction.None), "Đang bận / bị khựng: chờ");
                return;
            }
            Bounds floor = stage.bounds;
            Vector2 position = transform.position;
            Vector2 offset = opponent.transform.position - transform.position;
            int facing = offset.x < 0 ? -1 : 1;
            float gap = Mathf.Abs(offset.x);
            float safeLeft = floor.min.x + .65f, safeRight = floor.max.x - .65f;
            bool outside = position.x < safeLeft || position.x > safeRight;
            if (!motor.Grounded && (outside || position.y < floor.max.y - .25f))
            {
                State = FighterAIState.Recover;
                float landingX = Mathf.Clamp(position.x, safeLeft, safeRight);
                int home = landingX < position.x ? -1 : 1;
                bool risingNeeded = motor.Velocity.y < 0 && position.y < floor.max.y + .5f;
                bool airJump = risingNeeded && !combat.Busy && motor.CanJump;
                bool boost = risingNeeded && !airJump && combat.CanStartRecovery;
                ApplyDecision(new FighterDecision(home, airJump, false, home,
                    boost ? FighterAction.Recovery : FighterAction.None), airJump ? "Ngoài sân: nhảy về" : boost ? "Ngoài sân: dùng hồi sân" : "Lái về vùng an toàn");
                return;
            }

            if (combat.Busy) return;
            float move = gap > 1.1f ? facing : 0;
            // Guard the physical stage edge even when the opponent is off-stage.
            if (motor.Grounded && ((position.x <= safeLeft && move < 0) || (position.x >= safeRight && move > 0)))
                move = outside ? (position.x < floor.center.x ? 1 : -1) : 0;
            bool jump = motor.CanJump && offset.y > .9f && gap < 2;
            if (opponent.Attacking && gap < 2 && Mathf.Abs(offset.y) < 1.3f && motor.Grounded)
            {
                State = FighterAIState.Defend;
                bool roll = defense.ShieldHealth < 35;
                int away = position.x < floor.center.x ? 1 : -1;
                ApplyDecision(new FighterDecision(roll ? away : 0, false, !roll, facing,
                    roll ? FighterAction.Dodge : FighterAction.None), roll ? "Đối thủ ra đòn: lăn vì khiên yếu" : "Đối thủ ra đòn: che khiên");
                return;
            }

            // Utility scores compete on distance, height, vulnerability and small noise.
            float attackScore = gap < 1.45f && Mathf.Abs(offset.y) < 1 ? 2 + Random.value : -1;
            float strongScore = motor.Grounded && gap < 1.6f && Mathf.Abs(offset.y) < .8f &&
                (opponent.Stunned || opponent.Damage > 70) ? 2.3f + Random.value : -1;
            float specialScore = Time.time >= nextSpecial && gap > 1.6f && gap < 6 && Mathf.Abs(offset.y) < .7f ? 1 + Random.value : -1;
            float grabRange = combat.CharacterIndex == 1 ? 1.65f : 1.1f;
            bool hasGrab = combat.CharacterIndex == 1 ? combat.LinkSkills != null && combat.LinkSkills.Available : combat.MarioSkills != null && combat.MarioSkills.Available;
            bool canGrab = hasGrab && combat.CanStartAction && motor.Grounded && opponent.GetComponent<FighterMotor>().Grounded &&
                !opponent.Captured && !opponent.GrabProtected && !opponent.Invulnerable && !opponent.RoundLocked && !opponent.EntrancePlaying &&
                Time.time >= nextGrab && gap <= grabRange && Mathf.Abs(offset.y) < .65f;
            float grabScore = !canGrab ? -1 : opponent.GetComponent<FighterDefense>().Shielding ? 4.5f :
                opponent.Stunned ? 3.5f : 1.9f + Random.value;
            HasUtilityScores = true; AttackScore = attackScore; StrongScore = strongScore; SpecialScore = specialScore; GrabScore = grabScore;
            FighterAction action = FighterAction.None;
            float best = 0;
            if (attackScore > best) { best = attackScore; action = FighterAction.Attack; }
            if (strongScore > best) { best = strongScore; action = FighterAction.Strong; }
            if (specialScore > best) { best = specialScore; action = FighterAction.Special; }
            if (grabScore > best) action = FighterAction.Grab;
            if (opponent.Invulnerable) action = FighterAction.None;
            if (action == FighterAction.Special) nextSpecial = Time.time + 1.1f;
            State = action == FighterAction.None ? FighterAIState.Approach : FighterAIState.Attack;
            float bowHold = combat.CharacterIndex == 1 && action == FighterAction.Special
                ? Mathf.Lerp(FighterCombat.BowDrawSeconds, FighterCombat.BowDrawSeconds + FighterCombat.BowChargeSeconds,
                    Mathf.InverseLerp(1.6f, 7, gap)) : 0;
            LinkMove skill = LinkMove.None;
            if (combat.LinkSkills != null && combat.LinkSkills.Available)
            {
                if (combat.LinkSkills.FinalReady && !opponent.GrabProtected && gap < 3) skill = LinkMove.Final;
                else if (action == FighterAction.Special)
                {
                    float variety = Random.value;
                    if (variety < .35f) skill = LinkMove.Boomerang;
                    else if (variety < .6f && gap < 4) skill = LinkMove.Bomb;
                }
                else if (action == FighterAction.Strong) skill = Random.value < .3f ? LinkMove.DownSmash : LinkMove.ForwardSmash;
                else if (action == FighterAction.Attack && !motor.Grounded && Mathf.Abs(offset.y) > .5f)
                    skill = offset.y > 0 ? LinkMove.UpAir : LinkMove.DownAir;
            }
            MarioMove marioSkill = MarioMove.None;
            if (combat.MarioSkills != null && combat.MarioSkills.Available)
            {
                if (combat.MarioSkills.FinalReady && gap < 5) marioSkill = MarioMove.Final;
                else if (action == FighterAction.Grab && combat.CanStartAction &&
                    combat.MarioSkills.SpinCooldownRemaining <= 0 && Random.value < .4f)
                    marioSkill = MarioMove.StarSpin;
                else if (action == FighterAction.Attack && !motor.Grounded && Mathf.Abs(offset.y) > .5f) marioSkill = offset.y > 0 ? MarioMove.UpAir : MarioMove.DownAir;
                else if (action == FighterAction.Attack && motor.Grounded && Random.value < .25f) marioSkill = MarioMove.UpTilt;
                else if (action == FighterAction.Strong) marioSkill = Random.value < .3f ? MarioMove.DownSmash : MarioMove.ForwardSmash;
            }
            if (action == FighterAction.Grab) { move = 0; jump = false; }
            ApplyDecision(new FighterDecision(move, jump, false, facing, action, bowHold, skill, marioSkill),
                opponent.Invulnerable ? "Đối thủ bất tử: chưa đánh" : skill != LinkMove.None || marioSkill != MarioMove.None ? "Chọn chiêu theo tình huống" :
                action == FighterAction.Grab ? (opponent.GetComponent<FighterDefense>().Shielding ? "Grab để bắt đối thủ giữ khiên" : "Trong tầm: chọn grab") :
                action == FighterAction.None ? (move == 0 ? "Giữ vị trí trong tầm" : "Tiếp cận đối thủ") : "Chọn hành động có điểm cao nhất");
            if (action == FighterAction.Grab && (combat.LinkSkills != null && combat.LinkSkills.Current == LinkMove.Grab ||
                combat.MarioSkills != null && combat.MarioSkills.Current == MarioMove.Grab)) nextGrab = Time.time + 1.4f;
        }
    }
}
