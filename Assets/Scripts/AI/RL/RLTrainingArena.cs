using System.Collections;
using UnityEngine;
using Unity.MLAgents;

namespace SmashPixel
{
    [DefaultExecutionOrder(200)]
    public sealed class RLTrainingArena : MonoBehaviour
    {
        [SerializeField] private SmashPixelAgent[] agents;
        [SerializeField] private FighterCombat[] fighters;
        [SerializeField] private RoundController round;
        [SerializeField] private Collider2D stage;
        private readonly int[] stocks = new int[2];
        private readonly bool[] recoveryPending = new bool[2], recoveryRewarded = new bool[2];
        private readonly bool[] recoveryAvailable = new bool[2];
        private bool ready;

        public void Configure(SmashPixelAgent[] policies, FighterCombat[] actors, RoundController match, Collider2D floor)
        { agents = policies; fighters = actors; round = match; stage = floor; }

        private IEnumerator Start()
        {
            yield return null;
            fighters[0].DamageTaken += MarioHit;
            fighters[1].DamageTaken += LinkHit;
            BeginRound();
            ready = true;
        }
        private void MarioHit(float damage) => RewardDamage(0, damage);
        private void LinkHit(float damage) => RewardDamage(1, damage);
        private void RewardDamage(int player, float damage)
        {
            agents[player].AddReward(-damage * .002f);
            agents[1 - player].AddReward(damage * .002f);
            Academy.Instance.StatsRecorder.Add("Combat/Damage", damage);
        }
        private void BeginRound()
        {
            round.Restart();
            float gap = Random.Range(1.2f, 3f);
            int side = Random.value < .5f ? 1 : -1;
            for (int i = 0; i < 2; i++)
            {
                var body = fighters[i].GetComponent<Rigidbody2D>();
                body.position = new Vector2((i == 0 ? -1 : 1) * side * gap, body.position.y);
                stocks[i] = round.Stocks(i);
                recoveryPending[i] = recoveryRewarded[i] = false;
                recoveryAvailable[i] = true;
            }
        }
        private void LateUpdate()
        {
            if (!ready) return;
            for (int i = 0; i < 2; i++)
            {
                int lost = stocks[i] - round.Stocks(i);
                if (lost > 0)
                {
                    agents[i].AddReward(-lost);
                    agents[1 - i].AddReward(lost);
                    recoveryPending[i] = recoveryRewarded[i] = false;
                    Academy.Instance.StatsRecorder.Add("Match/StocksLost", lost);
                }
                stocks[i] = round.Stocks(i);
                var motor = fighters[i].GetComponent<FighterMotor>();
                Bounds floor = stage.bounds;
                Vector2 position = fighters[i].transform.position;
                bool offstage = position.x < floor.min.x || position.x > floor.max.x || position.y < floor.max.y - .2f;
                if (recoveryAvailable[i] && !fighters[i].RecoveryAvailable && !motor.Grounded && offstage)
                    recoveryPending[i] = true;
                if (recoveryPending[i] && motor.Grounded && !recoveryRewarded[i])
                {
                    agents[i].AddReward(.02f);
                    recoveryRewarded[i] = true;
                    Academy.Instance.StatsRecorder.Add("Combat/RecoveryLandings", 1);
                }
                recoveryAvailable[i] = fighters[i].RecoveryAvailable;
            }
            if (!round.Finished) return;
            for (int i = 0; i < 2; i++)
            {
                if (round.Winner >= 0) agents[i].AddReward(round.Winner == i ? .5f : -.5f);
                agents[i].EndEpisode();
            }
            BeginRound();
        }
        private void OnDestroy()
        {
            if (fighters == null || fighters.Length != 2) return;
            if (fighters[0] != null) fighters[0].DamageTaken -= MarioHit;
            if (fighters[1] != null) fighters[1].DamageTaken -= LinkHit;
        }
    }
}
