using UnityEngine;

namespace Quadra
{
    /// <summary>
    /// Applies a reusable formation asset to the team's spawn transforms.
    /// Place this component on the team root and assign the three spawn points.
    /// </summary>
    public class TeamFormationController : MonoBehaviour
    {
        [SerializeField] private TeamSide side = TeamSide.Home;
        [SerializeField] private Transform[] spawnPoints;
        [SerializeField] private Vector3 formationOrigin;
        [SerializeField] private FormationDefinition formation;
        [SerializeField] private bool mirrorForwardAxis;

        public FormationDefinition CurrentFormation => formation;

        private void Awake()
        {
            FormationDefinition selected = MatchSetupSelection.GetFormation(side);
            if (selected) formation = selected;
            ApplyFormation();
        }

        public bool ApplyFormation(FormationDefinition newFormation)
        {
            if (!newFormation) return false;
            formation = newFormation;
            MatchSetupSelection.SetFormation(side, newFormation);
            return ApplyFormation();
        }

        public bool ApplyFormation()
        {
            if (!formation || spawnPoints == null || spawnPoints.Length == 0)
            {
                Debug.LogWarning("QUADRA: formação ou pontos de posicionamento não configurados.", this);
                return false;
            }

            Vector3[] offsets = formation.PlayerOffsets;
            if (offsets == null || offsets.Length < spawnPoints.Length)
            {
                Debug.LogError("QUADRA: a formação precisa ter pelo menos um ponto para cada jogador.", this);
                return false;
            }

            for (int i = 0; i < spawnPoints.Length; i++)
            {
                Transform point = spawnPoints[i];
                if (!point) continue;

                Vector3 offset = offsets[i];
                if (mirrorForwardAxis) offset.z *= -1f;

                point.localPosition = formationOrigin + offset;
                point.localRotation = mirrorForwardAxis ? Quaternion.Euler(0f, 180f, 0f) : Quaternion.identity;
            }

            return true;
        }
    }
}
