using UnityEngine;

namespace Quadra
{
    [CreateAssetMenu(menuName = "QUADRA/Team Definition", fileName = "Team")]
    public class TeamDefinition : ScriptableObject
    {
        [SerializeField] private string teamName = "Street Crew";
        [SerializeField] private Color primaryColor = Color.black;
        [SerializeField] private Color secondaryColor = Color.white;
        [SerializeField, Range(1, 99)] private int pace = 70;
        [SerializeField, Range(1, 99)] private int control = 70;
        [SerializeField, Range(1, 99)] private int shooting = 70;

        public string TeamName => teamName;
        public Color PrimaryColor => primaryColor;
        public Color SecondaryColor => secondaryColor;
        public int Pace => pace;
        public int Control => control;
        public int Shooting => shooting;
    }
}