using UnityEngine;

namespace Quadra
{
    [CreateAssetMenu(menuName = "QUADRA/Formation Definition", fileName = "Formation")]
    public class FormationDefinition : ScriptableObject
    {
        [SerializeField] private string formationName = "1-1-1";
        [Tooltip("Local-space offsets from the team's center, one per outfield player.")]
        [SerializeField] private Vector3[] playerOffsets = new Vector3[3]
        {
            new Vector3(0f, 0f, -2f),
            new Vector3(-2f, 0f, 1.5f),
            new Vector3(2f, 0f, 1.5f)
        };

        public string FormationName => formationName;
        public Vector3[] PlayerOffsets => playerOffsets;
    }
}