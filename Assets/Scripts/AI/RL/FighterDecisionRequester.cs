using UnityEngine;
using Unity.MLAgents;

namespace SmashPixel
{
    // Reconnects after script reload and unsubscribes when switching back to human control.
    [DefaultExecutionOrder(10)]
    [RequireComponent(typeof(SmashPixelAgent))]
    public sealed class FighterDecisionRequester : MonoBehaviour
    {
        [SerializeField, Min(1)] private int decisionPeriod = 5;
        private SmashPixelAgent agent;

        private void OnEnable()
        {
            agent = GetComponent<SmashPixelAgent>();
            Academy.Instance.AgentPreStep -= Request;
            Academy.Instance.AgentPreStep += Request;
        }

        private void OnDisable()
        {
            if (Academy.IsInitialized)
                Academy.Instance.AgentPreStep -= Request;
        }

        private void Request(int step)
        {
            if (!isActiveAndEnabled || agent == null || !agent.isActiveAndEnabled) return;
            if (step % Mathf.Max(1, decisionPeriod) == 0) agent.RequestDecision();
            else agent.RequestAction();
        }
    }
}
