using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

namespace SmashPixel
{
    public sealed class SmashPixelAgent : Agent
    {
        public const int ObservationCount = 32;
        public int DecisionsReceived { get; private set; }
        [SerializeField] private FighterCombat opponent;
        [SerializeField] private Collider2D stage;
        [SerializeField] private RoundController round;
        private FighterCombat combat;
        private FighterDefense defense;
        private FighterMotor motor;
        private FighterAgentControl control;

        public void Configure(FighterCombat enemy, Collider2D floor, RoundController match)
        { opponent = enemy; stage = floor; round = match; }

        public override void Initialize()
        {
            combat = GetComponent<FighterCombat>();
            defense = GetComponent<FighterDefense>();
            motor = GetComponent<FighterMotor>();
            control = GetComponent<FighterAgentControl>();
        }

        public override void OnEpisodeBegin() => control.Clear();

        public override void CollectObservations(VectorSensor sensor)
        {
            // Agents send one final observation while an episode or scene is closing.
            if (combat == null || opponent == null || stage == null || round == null ||
                motor == null || defense == null || opponent.GetComponent<FighterMotor>() == null ||
                opponent.GetComponent<FighterDefense>() == null)
            {
                for (int i = 0; i < ObservationCount; i++) sensor.AddObservation(0f);
                return;
            }
            Bounds floor = stage.bounds;
            float width = Mathf.Max(1, floor.size.x);
            Vector2 self = transform.position;
            Vector2 delta = opponent.transform.position - transform.position;
            sensor.AddObservation((self.x - floor.center.x) / width);
            sensor.AddObservation((self.y - floor.max.y) / 6);
            sensor.AddObservation(delta.x / width);
            sensor.AddObservation(delta.y / 6);
            sensor.AddObservation(motor.Velocity / 12);
            sensor.AddObservation(opponent.GetComponent<FighterMotor>().Velocity / 12);
            ObserveFighter(sensor, combat);
            ObserveFighter(sensor, opponent);
            FighterProjectile nearest = null;
            float distance = float.PositiveInfinity;
            foreach (var shot in FindObjectsByType<FighterProjectile>(FindObjectsSortMode.None))
            {
                float candidate = ((Vector2)shot.transform.position - self).sqrMagnitude;
                if (candidate < distance) { nearest = shot; distance = candidate; }
            }
            Vector2 shotDelta = nearest == null ? Vector2.zero : (Vector2)nearest.transform.position - self;
            sensor.AddObservation(shotDelta.x / width);
            sensor.AddObservation(shotDelta.y / 6);
            sensor.AddObservation(nearest != null ? nearest.Velocity.x / 12 : 0);
            sensor.AddObservation(nearest != null && nearest.Owner == combat);
            sensor.AddObservation(nearest != null);
            sensor.AddObservation(combat.PlayerIndex);
        }

        private void ObserveFighter(VectorSensor sensor, FighterCombat fighter)
        {
            sensor.AddObservation(fighter.GetComponent<FighterMotor>().Grounded);
            sensor.AddObservation(fighter.Busy);
            sensor.AddObservation(fighter.Attacking);
            sensor.AddObservation(fighter.Stunned);
            sensor.AddObservation(fighter.Invulnerable);
            sensor.AddObservation(fighter.RecoveryAvailable);
            sensor.AddObservation(Mathf.Min(fighter.Damage, 300) / 300);
            sensor.AddObservation(fighter.GetComponent<FighterDefense>().ShieldHealth / 100);
            sensor.AddObservation(round.Stocks(fighter.PlayerIndex) / 3f);
        }

        public override void WriteDiscreteActionMask(IDiscreteActionMask mask)
        {
            bool ready = combat.CanStartAction;
            for (int action = 1; action < 8; action++)
                mask.SetActionEnabled(1, action, ready);
            mask.SetActionEnabled(1, 2, ready && motor.Grounded);
            mask.SetActionEnabled(1, 4, combat.CanStartRecovery);
            mask.SetActionEnabled(1, 5, (ready || defense.Shielding) && motor.Grounded && !combat.RoundLocked);
            mask.SetActionEnabled(1, 6, ready && motor.Grounded);
            mask.SetActionEnabled(1, 7, ready && motor.CanJump);
        }

        public override void OnActionReceived(ActionBuffers actions)
        {
            DecisionsReceived++;
            if (combat.RoundLocked || combat.EntrancePlaying) { control.Clear(); return; }
            int move = actions.DiscreteActions[0] - 1;
            int action = actions.DiscreteActions[1];
            int facing = opponent.transform.position.x < transform.position.x ? -1 : 1;
            FighterAction command = FighterAction.None;
            switch (action)
            {
                case 1: command = FighterAction.Attack; break;
                case 2: command = FighterAction.Strong; break;
                case 3: command = FighterAction.Special; break;
                case 4:
                    command = FighterAction.Recovery;
                    if (move != 0) facing = move;
                    break;
                case 6: command = FighterAction.Dodge; break;
            }
            control.Apply(new FighterDecision(move, action == 7, action == 5, facing, command));
        }

        public override void Heuristic(in ActionBuffers actionsOut)
        {
            var discrete = actionsOut.DiscreteActions;
            discrete[0] = 1;
            discrete[1] = 0;
        }
    }
}
